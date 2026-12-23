using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Ajaia.Docs.Api.Data;
using Ajaia.Docs.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Ajaia.Docs.Tests;

[Collection(nameof(ApiCollection))]
public class AuthTests(ApiFixture api)
{
    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });

    /// <summary>Sends a token made by hand, starting from one the API would accept.</summary>
    private async Task<HttpStatusCode> SendTokenAsync(
        Action<SecurityTokenDescriptor>? change = null, HttpMethod? method = null, string path = "/api/auth/me")
    {
        await using var scope = api.Services.CreateAsyncScope();
        var userId = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.Select(u => u.Id).FirstAsync();
        var rules = api.Services.GetRequiredService<TokenService>().ValidationParameters;
        var token = new SecurityTokenDescriptor
        {
            Issuer = rules.ValidIssuer,
            Audience = rules.ValidAudience,
            Subject = new ClaimsIdentity([new Claim("sub", userId.ToString())]),
            Expires = DateTime.UtcNow.AddMinutes(10),
            SigningCredentials = new SigningCredentials(rules.IssuerSigningKey, SecurityAlgorithms.HmacSha256),
        };
        change?.Invoke(token);

        var request = new HttpRequestMessage(method ?? HttpMethod.Get, path);
        if (method == HttpMethod.Post) request.Content = JsonContent.Create(new { title = "x" });
        request.Headers.Add("Cookie", $"{TokenService.CookieName}={new JsonWebTokenHandler().CreateToken(token)}");
        return (await api.CreateClient().SendAsync(request)).StatusCode;
    }

    [Fact]
    public async Task Only_tokens_this_server_issued_and_that_have_not_expired_are_accepted()
    {
        Assert.Equal(HttpStatusCode.OK, await SendTokenAsync()); // proves the ones below fail for their own reason

        Assert.Equal(HttpStatusCode.Unauthorized, await SendTokenAsync(t =>
        {
            t.NotBefore = t.IssuedAt = DateTime.UtcNow.AddMinutes(-20);
            t.Expires = DateTime.UtcNow.AddMinutes(-5);
        }));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendTokenAsync(t => t.SigningCredentials = new SigningCredentials(
            new SymmetricSecurityKey(new byte[32]), SecurityAlgorithms.HmacSha256)));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendTokenAsync(t => t.SigningCredentials = null)); // alg: none
        Assert.Equal(HttpStatusCode.Unauthorized, await SendTokenAsync(t => t.Issuer = "someone-else"));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendTokenAsync(t => t.Audience = "something-else"));
    }

    [Theory]
    [InlineData("GET", "/api/documents")]
    [InlineData("POST", "/api/documents")]
    public async Task Token_of_a_removed_account_stops_working(string method, string path)
    {
        var status = await SendTokenAsync(
            t => t.Subject = new ClaimsIdentity([new Claim("sub", Guid.NewGuid().ToString())]), new HttpMethod(method), path);
        Assert.Equal(HttpStatusCode.Unauthorized, status);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_get_the_same_answer()
    {
        var client = api.CreateClient();
        var wrong = await LoginAsync(client, "james@ajaia.demo", "wrong");
        var unknown = await LoginAsync(client, "nobody@ajaia.demo", "wrong");

        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), (wrong.StatusCode, unknown.StatusCode));
        Assert.Contains("Incorrect email or password.", await wrong.Content.ReadAsStringAsync());
        Assert.Contains("Incorrect email or password.", await unknown.Content.ReadAsStringAsync());
        Assert.False(wrong.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Password_guessing_is_paused_even_when_the_guesses_arrive_together()
    {
        var client = api.CreateClient();
        const string email = "guessing-target@ajaia.demo"; // not a demo user, so other tests can still sign in

        var answers = await Task.WhenAll(Enumerable.Range(0, 15).Select(i => LoginAsync(client, email, $"guess {i}")));

        Assert.Equal(LoginThrottle.MaxFailures, answers.Count(a => a.StatusCode == HttpStatusCode.Unauthorized));
        Assert.Equal(5, answers.Count(a => a.StatusCode == HttpStatusCode.TooManyRequests));
    }

    [Fact]
    public async Task Session_cookie_is_hidden_from_scripts_and_other_sites()
    {
        var response = await LoginAsync(api.CreateClient(), "alex@ajaia.demo", DemoData.Password);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=lax", cookie);
    }

    [Fact]
    public async Task Signing_out_ends_the_session_in_the_browser()
    {
        var alex = await api.SignInAsync("alex");
        Assert.Equal(HttpStatusCode.NoContent, (await alex.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await alex.GetAsync("/api/documents")).StatusCode);
    }

    [Fact]
    public async Task Passwords_are_stored_as_salted_hashes()
    {
        await using var scope = api.Services.CreateAsyncScope();
        var users = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.AsNoTracking().ToListAsync();

        Assert.DoesNotContain(users, u => u.PasswordHash.Contains(DemoData.Password));
        Assert.Equal(users.Count, users.Select(u => u.PasswordHash).Distinct().Count()); // same password, different salts
        Assert.All(users, u => Assert.Equal(PasswordVerificationResult.Success,
            new PasswordHasher<User>().VerifyHashedPassword(u, u.PasswordHash, DemoData.Password)));
    }
}
