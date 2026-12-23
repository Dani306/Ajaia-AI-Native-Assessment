using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Ajaia.Docs.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ajaia.Docs.Tests;

[Collection(nameof(ApiCollection))]
public class SaveTests(ApiFixture api)
{
    private static JsonElement Paragraph(string text) => JsonSerializer.SerializeToElement(new
    {
        type = "doc",
        content = new[] { new { type = "paragraph", content = new[] { new { type = "text", text } } } },
    });

    [Fact]
    public async Task Of_several_saves_at_once_exactly_one_wins()
    {
        var alex = await api.SignInAsync("alex");
        var id = await alex.CreateDocumentAsync();

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => alex.SaveAsync(id, Paragraph($"save {i}"), 1)));

        Assert.Equal(1, answers.Count(a => a.StatusCode == HttpStatusCode.OK));
        Assert.Equal(7, answers.Count(a => a.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Deeply_nested_lists_can_be_saved_and_reopened()
    {
        object node = new { type = "paragraph", content = new[] { new { type = "text", text = "deep", marks = new[] { new { type = "bold" } } } } };
        for (var level = 0; level < 12; level++)
        {
            node = new { type = "bulletList", content = new[] { new { type = "listItem", content = new[] { new { type = "paragraph" }, node } } } };
        }
        var content = JsonSerializer.SerializeToElement(new { type = "doc", content = new[] { node } });
        var alex = await api.SignInAsync("alex");
        var id = await alex.CreateDocumentAsync();

        (await alex.SaveAsync(id, content, 1)).EnsureSuccessStatusCode();

        var reopened = await alex.GetAsync($"/api/documents/{id}").JsonAsync();
        Assert.True(JsonElement.DeepEquals(content, reopened.GetProperty("content")));
    }

    [Fact]
    public async Task Text_that_looks_like_an_escape_code_is_kept()
    {
        var content = Paragraph("""print("\u0000") </script> 🚀""");
        var alex = await api.SignInAsync("alex");
        var id = await alex.CreateDocumentAsync();

        (await alex.SaveAsync(id, content, 1)).EnsureSuccessStatusCode();

        var reopened = await alex.GetAsync($"/api/documents/{id}").JsonAsync();
        Assert.True(JsonElement.DeepEquals(content, reopened.GetProperty("content")));
    }

    [Theory]
    [InlineData("""{"type":"paragraph","content":[{"type":"text","text":"\ud800"}]}""")] // half an emoji
    [InlineData("""{"type":"paragraph","content":[{"type":"text","text":"a\u0000"}]}""")]
    [InlineData("""{"type":"paragraph","\ud800":1}""")]
    [InlineData("""{"type":"paragraph","attrs":{"onclick":"x"}}""")]
    [InlineData("""{"type":"paragraph","content":[{"type":"hardBreak","content":[{"type":"script"}]}]}""")]
    [InlineData("""{"type":"paragraph","content":[{"type":"heading","attrs":{"level":1}}]}""")]
    [InlineData("""{"type":"heading","attrs":{"level":9}}""")]
    [InlineData("""{"type":"heading"}""")]
    [InlineData("""{"type":"orderedList","attrs":{"start":1e999999},"content":[{"type":"listItem","content":[{"type":"paragraph"}]}]}""")]
    [InlineData("""{"type":"listItem","content":[{"type":"paragraph"}]}""")]
    [InlineData("""{"type":"bulletList"}""")]
    [InlineData("""{"type":"text","text":"x"}""")]
    [InlineData("""{"type":"script","type":"paragraph"}""")]
    public async Task Malformed_content_gets_a_400_and_is_not_stored(string node)
    {
        var alex = await api.SignInAsync("alex");
        var id = await alex.CreateDocumentAsync();
        var body = """{"baseVersion":1,"content":{"type":"doc","content":[NODE]}}""".Replace("NODE", node);

        var response = await alex.PutAsync($"/api/documents/{id}/content", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("Ajaia.Docs", await response.Content.ReadAsStringAsync());
        Assert.Equal(1, (await alex.GetAsync($"/api/documents/{id}").JsonAsync()).GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task Everything_the_editor_can_produce_is_accepted()
    {
        var content = JsonElement.Parse("""
            {"type":"doc","content":[
              {"type":"heading","attrs":{"level":1,"textAlign":null}},
              {"type":"paragraph","attrs":{"textAlign":"right"},"content":[
                {"type":"text","text":"a","marks":[{"type":"bold"},{"type":"italic"},{"type":"underline"},{"type":"strike"}]},
                {"type":"hardBreak","marks":[{"type":"bold"}]},{"type":"text","text":"b","marks":[{"type":"code"}]}]},
              {"type":"orderedList","attrs":{"start":3,"type":null},"content":[
                {"type":"listItem","content":[{"type":"paragraph","attrs":{"textAlign":null}},{"type":"blockquote","content":[{"type":"paragraph"}]}]}]},
              {"type":"codeBlock","attrs":{"language":null},"content":[{"type":"text","text":"x\ny"}]},
              {"type":"horizontalRule"},{"type":"paragraph"}]}
            """);
        var alex = await api.SignInAsync("alex");
        var id = await alex.CreateDocumentAsync();
        Assert.Equal(HttpStatusCode.OK, (await alex.SaveAsync(id, content, 1)).StatusCode);
    }

    [Fact]
    public async Task Null_character_in_a_name_is_a_400()
    {
        var alex = await api.SignInAsync("alex");
        var id = await alex.CreateDocumentAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await alex.PostAsJsonAsync("/api/documents", new { title = "a\0b" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await alex.PatchAsJsonAsync($"/api/documents/{id}", new { title = "a\0b" })).StatusCode);
    }

    [Fact]
    public async Task Using_a_document_while_it_is_deleted_never_causes_a_server_error()
    {
        var alex = await api.SignInAsync("alex");
        for (var round = 0; round < 5; round++)
        {
            var url = $"/api/documents/{await alex.CreateDocumentAsync()}";
            var answers = await Task.WhenAll(
                alex.GetAsync(url), alex.PatchAsJsonAsync(url, new { title = "Renamed" }), alex.GetAsync(url),
                alex.DeleteAsync(url), alex.PatchAsJsonAsync(url, new { title = "Again" }), alex.GetAsync(url));
            Assert.DoesNotContain(answers, a => a.StatusCode == HttpStatusCode.InternalServerError);
        }
    }

    [Fact]
    public async Task Errors_and_private_data_carry_the_security_headers()
    {
        var alex = await api.SignInAsync("alex");
        var missing = await alex.GetAsync($"/api/documents/{Guid.NewGuid()}");
        var found = await alex.GetAsync($"/api/documents/{await alex.CreateDocumentAsync()}");

        Assert.All([missing, found], response =>
        {
            Assert.True(response.Headers.Contains("X-Content-Type-Options"));
            Assert.True(response.Headers.Contains("Content-Security-Policy"));
            Assert.True(response.Headers.CacheControl!.NoStore);
        });
    }

    [Fact]
    public async Task Migrations_match_the_model()
    {
        await using var scope = api.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;
        Assert.False(database.HasPendingModelChanges());
        Assert.Empty(await database.GetPendingMigrationsAsync());
    }
}
