using System.Security.Claims;
using System.Security.Cryptography;
using Ajaia.Docs.Api.Data;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Ajaia.Docs.Api.Services;

public class TokenService
{
    public const string CookieName = "ajaia_session";
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(12);
    private const string Issuer = "ajaia-docs";

    private readonly SymmetricSecurityKey _key;

    public TokenService(IConfiguration configuration, IHostEnvironment environment)
    {
        var secret = configuration["Jwt:Key"];
        if (string.IsNullOrEmpty(secret) && environment.IsDevelopment())
        {
            // No key to configure or commit locally; restarting the API signs everyone out.
            _key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
            return;
        }
        if (secret is null || secret.Length < 32)
        {
            throw new InvalidOperationException("Set Jwt__Key to a random value of at least 32 characters.");
        }
        _key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(secret));
    }

    public TokenValidationParameters ValidationParameters => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Issuer,
        IssuerSigningKey = _key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.FromMinutes(1),
    };

    public string Create(User user) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = Issuer,
        Audience = Issuer,
        Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString())]),
        Expires = DateTime.UtcNow.Add(Lifetime),
        SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256),
    });
}
