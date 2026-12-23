using System.Linq.Expressions;
using System.Text.Json;
using Ajaia.Docs.Api.Contracts;
using Ajaia.Docs.Api.Data;
using Ajaia.Docs.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Ajaia.Docs.Api.Services;

/// <summary>Every method takes the acting user's id and checks access before doing anything.</summary>
public class DocumentService(AppDbContext db, ILogger<DocumentService> logger)
{
    public const int MaxListed = 200;
    public const string DefaultTitle = "Untitled document";

    public async Task<List<DocumentSummary>> ListAsync(Guid userId, CancellationToken ct) =>
        await ReadableBy(userId)
            .OrderByDescending(d => d.UpdatedAt)
            .Take(MaxListed)
            .Select(ToSummary(userId))
            .ToListAsync(ct);

    public async Task<DocumentResponse> GetAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var readable = ReadableBy(userId).Where(d => d.Id == id);
        var summary = await readable.Select(ToSummary(userId)).SingleOrDefaultAsync(ct)
            ?? throw NotFound(userId, id);
        var body = await readable.Select(d => new { d.ContentJson, d.Version }).SingleOrDefaultAsync(ct)
            ?? throw NotFound(userId, id);

        return new DocumentResponse(summary.Id, summary.Title, summary.Access, summary.Owner, summary.ShareCount,
            summary.CreatedAt, summary.UpdatedAt, body.Version, JsonElement.Parse(body.ContentJson));
    }

    public async Task<DocumentResponse> CreateAsync(
        Guid userId, string? title, string contentJson, CancellationToken ct)
    {
        var document = new Document
        {
            OwnerId = userId,
            Title = string.IsNullOrWhiteSpace(title) ? DefaultTitle : title.Trim(),
            ContentJson = contentJson,
        };
        db.Documents.Add(document);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("User {UserId} created document {DocumentId}", userId, document.Id);
        return await GetAsync(userId, document.Id, ct);
    }

    public async Task<DocumentSummary> RenameAsync(Guid userId, Guid id, string title, CancellationToken ct)
    {
        // Leaves Version alone: a rename must not make someone's unsaved typing conflict.
        var renamed = await EditableBy(userId).Where(d => d.Id == id).ExecuteUpdateAsync(update => update
            .SetProperty(d => d.Title, title.Trim())
            .SetProperty(d => d.UpdatedAt, DateTime.UtcNow), ct);
        if (renamed == 0) await RequireAccessAsync(userId, id, AccessLevel.Editor, ct); // says why
        return await ReadableBy(userId).Where(d => d.Id == id).Select(ToSummary(userId)).SingleOrDefaultAsync(ct)
            ?? throw NotFound(userId, id);
    }

    /// <summary>
    /// Saves only if the edit was based on the latest version. The access check, version check and
    /// write are one SQL statement, so two people saving at once can't overwrite each other and
    /// nothing is saved once access has been removed.
    /// </summary>
    public async Task<SaveContentResponse> SaveContentAsync(
        Guid userId, Guid id, string contentJson, int baseVersion, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var saved = await EditableBy(userId).Where(d => d.Id == id && d.Version == baseVersion)
            .ExecuteUpdateAsync(update => update
                .SetProperty(d => d.ContentJson, contentJson)
                .SetProperty(d => d.Version, d => d.Version + 1)
                .SetProperty(d => d.UpdatedAt, now), ct);
        if (saved == 1) return new SaveContentResponse(baseVersion + 1, now);

        await RequireAccessAsync(userId, id, AccessLevel.Editor, ct);
        throw new ApiException(StatusCodes.Status409Conflict,
            "This document was changed somewhere else after you opened it.");
    }

    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken ct)
    {
        await RequireAccessAsync(userId, id, AccessLevel.Owner, ct);
        await db.Documents.Where(d => d.Id == id).ExecuteDeleteAsync(ct);
        logger.LogInformation("User {UserId} deleted document {DocumentId}", userId, id);
    }

    /// <summary>
    /// Throws unless the user has the required access. People with no access get 404 rather than
    /// 403, so guessing ids doesn't reveal which documents exist.
    /// </summary>
    public async Task RequireAccessAsync(Guid userId, Guid id, AccessLevel required, CancellationToken ct)
    {
        var found = await db.Documents.Where(d => d.Id == id)
            .Select(d => new
            {
                IsOwner = d.OwnerId == userId,
                Permission = d.Shares.Where(s => s.UserId == userId)
                    .Select(s => (SharePermission?)s.Permission).SingleOrDefault(),
            })
            .SingleOrDefaultAsync(ct);

        AccessLevel? access = found switch
        {
            null => null,
            { IsOwner: true } => AccessLevel.Owner,
            { Permission: SharePermission.Editor } => AccessLevel.Editor,
            { Permission: SharePermission.Viewer } => AccessLevel.Viewer,
            _ => null,
        };
        if (access is null)
        {
            throw NotFound(userId, id);
        }
        if (access < required)
        {
            logger.LogWarning("User {UserId} with {Access} access was refused {Required} access to document {DocumentId}",
                userId, access, required, id);
            throw new ApiException(StatusCodes.Status403Forbidden, required == AccessLevel.Owner
                ? "Only the owner can do this."
                : "You have view-only access to this document.");
        }
    }

    private IQueryable<Document> ReadableBy(Guid userId) =>
        db.Documents.Where(d => d.OwnerId == userId || d.Shares.Any(s => s.UserId == userId));

    private IQueryable<Document> EditableBy(Guid userId) => db.Documents.Where(d => d.OwnerId == userId
        || d.Shares.Any(s => s.UserId == userId && s.Permission == SharePermission.Editor));

    private ApiException NotFound(Guid userId, Guid id)
    {
        logger.LogWarning("User {UserId} asked for document {DocumentId}, which is missing or not shared with them",
            userId, id);
        return new ApiException(StatusCodes.Status404NotFound,
            "This document doesn't exist, or you don't have access to it.");
    }

    private static Expression<Func<Document, DocumentSummary>> ToSummary(Guid userId) => d => new DocumentSummary(
        d.Id,
        d.Title,
        d.OwnerId == userId ? AccessLevel.Owner
            : d.Shares.Any(s => s.UserId == userId && s.Permission == SharePermission.Editor) ? AccessLevel.Editor
            : AccessLevel.Viewer,
        new UserResponse(d.Owner.Id, d.Owner.Name, d.Owner.Email),
        d.Shares.Count,
        d.CreatedAt,
        d.UpdatedAt);
}
