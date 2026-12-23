using Ajaia.Docs.Api.Infrastructure;
using Npgsql;

namespace Ajaia.Docs.Tests;

public class DatabaseUrlTests
{
    [Theory]
    [InlineData("postgresql://app:secret@db-host/docs", 5432, "secret", SslMode.Prefer)]
    [InlineData("postgres://app:p%40ss%3Aword@db-host:6000/docs?sslmode=require", 6000, "p@ss:word", SslMode.Require)]
    public void A_database_address_becomes_a_connection_string(string url, int port, string password, SslMode sslMode)
    {
        var result = new NpgsqlConnectionStringBuilder(DatabaseUrl.ToConnectionString(url));

        Assert.Equal(("db-host", port, "docs"), (result.Host, result.Port, result.Database));
        Assert.Equal(("app", password, sslMode), (result.Username, result.Password, result.SslMode));
    }

    [Fact]
    public void A_connection_string_is_left_alone()
    {
        const string value = "Host=localhost;Port=5433;Database=docs;Username=app;Password=secret";
        Assert.Equal(value, DatabaseUrl.ToConnectionString(value));
    }
}
