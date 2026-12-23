using Ajaia.Docs.Api.Contracts;
using Ajaia.Docs.Api.Data;
using Ajaia.Docs.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Ajaia.Docs.Api.Services;

/// <summary>Only a document's owner can see or change who has access to it.</summary>
public class ShareService(AppDbContext db, DocumentService documents, ILogger<ShareService> logger)
{
    public async Task<List<ShareResponse>> ListAsync(Guid userId, Guid documentId, CancellationToken ct)
    {
        await documents.RequireAccessAsync(userId, documentId, AccessLevel.Owner, ct);
        return await db.DocumentShares.Where(s => s.DocumentId == documentId)
            .OrderBy(s => s.User.Name)
            .Select(s => new ShareResponse(
                new UserResponse(s.User.Id, s.User.Name, s.User.Email), s.Permission, s.CreatedAt))
            .ToListAsync(ct);
    }

    /// <summary>Gives someone access, or changes the access they already have.</summary>
    public async Task<ShareResponse> SetAsync(
        Guid userId, Guid documentId, Guid targetUserId, SharePermission permission, CancellationToken ct)
    {
        await documents.RequireAccessAsync(userId, documentId, AccessLevel.Owner, ct);
        if (targetUserId == userId)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "You already own this document.");
        }
        if (!await db.Users.AnyAsync(u => u.Id == targetUserId, ct))
        {
            throw new ApiException(StatusCodes.Status404NotFound, "That person doesn't have an account.");
        }

        // One atomic statement, so a double click can't fail on a duplicate key.
        var name = permission.ToString();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "DocumentShares" ("DocumentId", "UserId", "Permission", "CreatedAt")
            VALUES ({documentId}, {targetUserId}, {name}, {DateTime.UtcNow})
            ON CONFLICT ("DocumentId", "UserId") DO UPDATE SET "Permission" = EXCLUDED."Permission"
            """, ct);
        logger.LogInformation("User {UserId} gave {TargetUserId} {Permission} access to {DocumentId}",
            userId, targetUserId, permission, documentId);

        return await db.DocumentShares.Where(s => s.DocumentId == documentId && s.UserId == targetUserId)
            .Select(s => new ShareResponse(
                new UserResponse(s.User.Id, s.User.Name, s.User.Email), s.Permission, s.CreatedAt))
            .SingleAsync(ct);
    }

    public async Task RevokeAsync(Guid userId, Guid documentId, Guid targetUserId, CancellationToken ct)
    {
        await documents.RequireAccessAsync(userId, documentId, AccessLevel.Owner, ct);
        await db.DocumentShares.Where(s => s.DocumentId == documentId && s.UserId == targetUserId)
            .ExecuteDeleteAsync(ct);
        logger.LogInformation("User {UserId} removed {TargetUserId} from {DocumentId}",
            userId, targetUserId, documentId);
    }

    /// <summary>Everyone a document could be shared with.</summary>
    public async Task<List<UserResponse>> ListOtherUsersAsync(Guid userId, CancellationToken ct) =>
        await db.Users.Where(u => u.Id != userId).OrderBy(u => u.Name).Take(100)
            .Select(u => new UserResponse(u.Id, u.Name, u.Email)).ToListAsync(ct);
}
