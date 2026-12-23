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

public static class DocumentRules
{
    /// <summary>PostgreSQL can't store the null character.</summary>
    public const string NoNullCharacter = @"[^\0]*";
    public const string TitleMessage = "Document names can't contain that character.";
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
    [MaxLength(AppDbContext.MaxTitleLength, ErrorMessage = "Document names can be up to 200 characters."),
     RegularExpression(DocumentRules.NoNullCharacter, ErrorMessage = DocumentRules.TitleMessage)]
    string? Title,
    JsonElement? Content);

public record RenameDocumentRequest(
    [Required(ErrorMessage = "Enter a document name."),
     MaxLength(AppDbContext.MaxTitleLength, ErrorMessage = "Document names can be up to 200 characters."),
     RegularExpression(DocumentRules.NoNullCharacter, ErrorMessage = DocumentRules.TitleMessage)]
    string Title);

/// <param name="BaseVersion">The version the edit started from.</param>
public record SaveContentRequest(JsonElement Content, [Range(1, int.MaxValue)] int BaseVersion);

public record SaveContentResponse(int Version, DateTime UpdatedAt);

/// <param name="Permission">Text rather than an enum, because enum parsing also accepts "viewer,editor".</param>
public record ShareRequest(
    [Required, AllowedValues("viewer", "editor", ErrorMessage = "Choose viewer or editor access.")] string Permission)
{
    public SharePermission ToPermission() => Permission == "editor" ? SharePermission.Editor : SharePermission.Viewer;
}

public record ShareResponse(UserResponse User, SharePermission Permission, DateTime CreatedAt);
