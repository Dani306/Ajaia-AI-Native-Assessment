using System.ComponentModel.DataAnnotations;

namespace Ajaia.Docs.Api.Contracts;

public record LoginRequest(
    [Required, EmailAddress, MaxLength(254), RegularExpression(DocumentRules.NoNullCharacter)] string Email,
    [Required, MaxLength(128)] string Password);

public record UserResponse(Guid Id, string Name, string Email);
