using Ajaia.Docs.Api.Contracts;
using Ajaia.Docs.Api.Data;
using Ajaia.Docs.Api.Services;

namespace Ajaia.Docs.Api.Infrastructure;

/// <summary>
/// Runs the sign-in path once before the app accepts requests. .NET prepares code and queries on
/// first use, which on a small server would otherwise make the first visitor wait.
/// </summary>
public static class WarmUp
{
    public static async Task RunAsync(IServiceProvider services)
    {
        try
        {
            await services.GetRequiredService<AuthService>()
                .VerifyCredentialsAsync(new LoginRequest("warm-up", "warm-up"), CancellationToken.None);
        }
        catch (ApiException)
        {
            // Expected: there is no such user.
        }
        services.GetRequiredService<TokenService>().Create(new User { Name = "", Email = "" });
        await services.GetRequiredService<DocumentService>().ListAsync(Guid.Empty, CancellationToken.None);
    }
}
