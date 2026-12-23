using Npgsql;

namespace Ajaia.Docs.Api.Infrastructure;

/// <summary>
/// Hosts such as Render provide the database as a postgresql:// address, which Npgsql doesn't
/// accept. Ordinary connection strings pass through unchanged.
/// </summary>
public static class DatabaseUrl
{
    public static string ToConnectionString(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var url) || url.Scheme is not ("postgres" or "postgresql"))
        {
            return value;
        }

        var login = url.UserInfo.Split(':', 2);
        return new NpgsqlConnectionStringBuilder
        {
            Host = url.Host,
            Port = url.Port > 0 ? url.Port : 5432,
            Database = Uri.UnescapeDataString(url.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(login[0]),
            Password = login.Length > 1 ? Uri.UnescapeDataString(login[1]) : null,
            SslMode = url.Query.Contains("sslmode=require") ? SslMode.Require : SslMode.Prefer,
        }.ConnectionString;
    }
}
