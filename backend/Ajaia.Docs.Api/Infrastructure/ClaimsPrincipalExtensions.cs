using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Ajaia.Docs.Api.Infrastructure;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? id
            : throw new ApiException(StatusCodes.Status401Unauthorized, "Please sign in again.");
}
