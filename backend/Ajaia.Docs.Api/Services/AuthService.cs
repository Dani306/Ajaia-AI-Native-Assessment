using Ajaia.Docs.Api.Contracts;
using Ajaia.Docs.Api.Data;
using Ajaia.Docs.Api.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ajaia.Docs.Api.Services;

public class AuthService(
    AppDbContext db, IPasswordHasher<User> hasher, LoginThrottle throttle, ILogger<AuthService> logger)
{
    // Checked when the email is unknown, so response time doesn't reveal which emails exist.
    private static readonly string DummyHash =
        new PasswordHasher<User>().HashPassword(null!, Guid.NewGuid().ToString());

    public async Task<User> VerifyCredentialsAsync(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (!throttle.TryBegin(email))
        {
            logger.LogWarning("Sign-in paused after too many wrong passwords for one account");
            throw new ApiException(StatusCodes.Status429TooManyRequests,
                "Too many sign-in attempts. Wait a minute, then try again.");
        }
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Email == email, ct);

        var result = hasher.VerifyHashedPassword(user!, user?.PasswordHash ?? DummyHash, request.Password);
        if (user is null || result == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Failed sign-in for {User}", user?.Id.ToString() ?? "an unknown account");
            throw new ApiException(StatusCodes.Status401Unauthorized, "Incorrect email or password.");
        }
        throttle.Succeeded(email);
        return user;
    }

    public async Task<UserResponse> GetUserAsync(Guid id, CancellationToken ct) =>
        await db.Users.Where(u => u.Id == id)
            .Select(u => new UserResponse(u.Id, u.Name, u.Email))
            .SingleOrDefaultAsync(ct)
        ?? throw new ApiException(StatusCodes.Status401Unauthorized, "Please sign in again.");
}
