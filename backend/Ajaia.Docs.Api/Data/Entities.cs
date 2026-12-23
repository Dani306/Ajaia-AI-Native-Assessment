namespace Ajaia.Docs.Api.Data;

public class User
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Name { get; set; }

    /// <summary>Always stored in lower case, so the unique index is case-insensitive.</summary>
    public required string Email { get; set; }
    public string PasswordHash { get; set; } = "";
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}

public class Document
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid OwnerId { get; init; }
    public User Owner { get; init; } = null!;
    public required string Title { get; set; }

    /// <summary>TipTap document JSON.</summary>
    public required string ContentJson { get; set; }

    /// <summary>Goes up with every content save. Lets the API reject saves based on old content.</summary>
    public int Version { get; set; } = 1;
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<DocumentShare> Shares { get; init; } = [];
}

/// <summary>Grants a non-owner access. Ownership lives only on <see cref="Document"/>.</summary>
public class DocumentShare
{
    public Guid DocumentId { get; init; }
    public Guid UserId { get; init; }
    public User User { get; init; } = null!;
    public SharePermission Permission { get; set; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}

public enum SharePermission
{
    Viewer,
    Editor,
}
