using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Ajaia.Docs.Api.Data;

namespace Ajaia.Docs.Api.Contracts;

/// <summary>What the current user may do with a document.</summary>
public enum AccessLevel
{
    Viewer,
    Editor,
    Owner,
}

public record DocumentSummary(
    Guid Id,
    string Title,
    AccessLevel Access,
    UserResponse Owner,
    int ShareCount,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record DocumentResponse(
    Guid Id,
    string Title,
    AccessLevel Access,
    UserResponse Owner,
    int ShareCount,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int Version,
    JsonElement Content);

public record CreateDocumentRequest(
    [MaxLength(AppDbContext.MaxTitleLength)] string? Title,
    JsonElement? Content);

public record RenameDocumentRequest(
    [Required(ErrorMessage = "Enter a document name."),
     MaxLength(AppDbContext.MaxTitleLength, ErrorMessage = "Document names can be up to 200 characters.")]
    string Title);

/// <param name="BaseVersion">The version the edit started from.</param>
public record SaveContentRequest(JsonElement Content, [Range(1, int.MaxValue)] int BaseVersion);

public record SaveContentResponse(int Version, DateTime UpdatedAt);

public record ShareRequest([Required, EnumDataType(typeof(SharePermission))] SharePermission? Permission);

public record ShareResponse(UserResponse User, SharePermission Permission, DateTime CreatedAt);
