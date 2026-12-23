using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ajaia.Docs.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Ajaia.Docs.Tests;

/// <summary>
/// Runs the real API against a temporary PostgreSQL database that is dropped afterwards.
/// Set TEST_DATABASE to use a server other than the local development one.
/// </summary>
public sealed class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _connectionString = new NpgsqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("TEST_DATABASE")
            ?? "Host=localhost;Port=5433;Username=postgres;Password=postgres")
    {
        Database = $"ajaia_docs_test_{Guid.NewGuid():N}",
    }.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("SeedDemoData", "true");
    }

    public Task InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (var scope = Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureDeletedAsync();
        }
        await DisposeAsync();
    }

    /// <summary>Signs in through the real login endpoint; the client keeps the cookie.</summary>
    public async Task<HttpClient> SignInAsync(string person)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new { email = $"{person}@ajaia.demo", password = DemoData.Password });
        response.EnsureSuccessStatusCode();
        return client;
    }
}

[CollectionDefinition(nameof(ApiCollection))]
public class ApiCollection : ICollectionFixture<ApiFixture>;

public static class ClientExtensions
{
    public static async Task<JsonElement> JsonAsync(this Task<HttpResponseMessage> request)
    {
        var response = await request;
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body}");
        return JsonElement.Parse(body);
    }

    public static async Task<Guid> CreateDocumentAsync(this HttpClient client, string title = "Test document") =>
        (await client.PostAsJsonAsync("/api/documents", new { title }).JsonAsync()).GetProperty("id").GetGuid();

    public static Task<HttpResponseMessage> SaveAsync(this HttpClient client, Guid id, object content, int baseVersion) =>
        client.PutAsJsonAsync($"/api/documents/{id}/content", new { content, baseVersion });

    public static async Task<HttpResponseMessage> ShareAsync(
        this HttpClient client, Guid id, string person, string permission)
    {
        var users = await client.GetAsync("/api/users").JsonAsync();
        var userId = users.EnumerateArray()
            .Single(u => u.GetProperty("email").GetString() == $"{person}@ajaia.demo").GetProperty("id").GetGuid();
        return await client.PutAsJsonAsync($"/api/documents/{id}/shares/{userId}", new { permission });
    }

    public static Task<HttpResponseMessage> ImportAsync(
        this HttpClient client, string fileName, byte[] bytes, string contentType = "text/plain")
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return client.PostAsync("/api/documents/import", new MultipartFormDataContent { { file, "file", fileName } });
    }
}
