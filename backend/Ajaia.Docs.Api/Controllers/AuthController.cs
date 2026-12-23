using Ajaia.Docs.Api.Contracts;
using Ajaia.Docs.Api.Infrastructure;
using Ajaia.Docs.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ajaia.Docs.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth, TokenService tokens, IHostEnvironment environment)
    : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<UserResponse> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await auth.VerifyCredentialsAsync(request, ct);
        Response.Cookies.Append(TokenService.CookieName, tokens.Create(user), CookieOptions(TokenService.Lifetime));
        return new UserResponse(user.Id, user.Name, user.Email);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(TokenService.CookieName, CookieOptions(null));
        return NoContent();
    }

    [HttpGet("me")]
    public Task<UserResponse> Me(CancellationToken ct) => auth.GetUserAsync(User.GetUserId(), ct);

    private CookieOptions CookieOptions(TimeSpan? maxAge) => new()
    {
        HttpOnly = true, // scripts can't read the token
        SameSite = SameSiteMode.Lax, // other sites can't send it with a POST, PUT or DELETE
        Secure = !environment.IsDevelopment(),
        MaxAge = maxAge,
        Path = "/",
    };
}
