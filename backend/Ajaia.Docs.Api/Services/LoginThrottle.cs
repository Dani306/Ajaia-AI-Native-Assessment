using Microsoft.Extensions.Caching.Memory;

namespace Ajaia.Docs.Api.Services;

/// <summary>
/// Slows down password guessing: after ten wrong passwords for one email, sign-in for it pauses
/// until a minute after the first. Kept in memory, which is enough while one server runs the app.
/// </summary>
public class LoginThrottle(IMemoryCache cache)
{
    public const int MaxFailures = 10;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private readonly Lock _lock = new();

    private sealed class Attempts { public int Count; }

    /// <summary>Counted before the password is checked, so many guesses at once can't slip through.</summary>
    public bool TryBegin(string email)
    {
        lock (_lock) // GetOrCreate alone could give simultaneous first guesses a counter each
        {
            var attempts = cache.GetOrCreate(KeyFor(email), entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = Window;
                return new Attempts();
            })!;
            return ++attempts.Count <= MaxFailures;
        }
    }

    public void Succeeded(string email) => cache.Remove(KeyFor(email));

    private static string KeyFor(string email) => $"login:{email}";
}
