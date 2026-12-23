using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Ajaia.Docs.Tests;

[Collection(nameof(ApiCollection))]
public class DocumentTests(ApiFixture api)
{
    private static readonly JsonElement RichContent = JsonElement.Parse("""
        {"type":"doc","content":[
          {"type":"heading","attrs":{"level":2,"textAlign":"center"},"content":[{"type":"text","text":"Q1 \"plan\" é 🚀"}]},
          {"type":"paragraph","content":[
            {"type":"text","marks":[{"type":"bold"},{"type":"italic"}],"text":"Bold italic"},
            {"type":"hardBreak"},
            {"type":"text","marks":[{"type":"underline"}],"text":"underlined"}]},
          {"type":"orderedList","attrs":{"start":3},"content":[
            {"type":"listItem","content":[
              {"type":"paragraph","content":[{"type":"text","text":"Outer"}]},
              {"type":"bulletList","content":[
                {"type":"listItem","content":[{"type":"paragraph","content":[{"type":"text","text":"Nested"}]}]}]}]}]}]}
        """);

    [Fact]
    public async Task Signed_in_user_creates_a_document_and_owns_it()
    {
        var alex = await api.SignInAsync("alex");

        var created = await alex.PostAsJsonAsync("/api/documents", new { title = "  Roadmap " }).JsonAsync();

        Assert.Equal("Roadmap", created.GetProperty("title").GetString());
        Assert.Equal("owner", created.GetProperty("access").GetString());
        Assert.Equal("alex@ajaia.demo", created.GetProperty("owner").GetProperty("email").GetString());
        var list = await alex.GetAsync("/api/documents").JsonAsync();
        Assert.Contains(list.EnumerateArray(), d => d.GetProperty("id").GetGuid() == created.GetProperty("id").GetGuid());
    }

    [Theory]
    [InlineData("GET", "/api/documents")]
    [InlineData("POST", "/api/documents")]
    [InlineData("GET", "/api/users")]
    [InlineData("GET", "/api/auth/me")]
    public async Task Endpoints_reject_people_who_are_not_signed_in(string method, string path)
    {
        var response = await api.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), path));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Formatting_and_structure_survive_saving_and_reopening()
    {
        var alex = await api.SignInAsync("alex");
        var id = await alex.CreateDocumentAsync();

        (await alex.SaveAsync(id, RichContent, 1)).EnsureSuccessStatusCode();

        // A new session proves the content came from the database.
        var reopened = await (await api.SignInAsync("alex")).GetAsync($"/api/documents/{id}").JsonAsync();
        Assert.True(JsonElement.DeepEquals(RichContent, reopened.GetProperty("content")));
        Assert.Equal(2, reopened.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task Save_based_on_an_old_version_is_rejected_and_changes_nothing()
    {
        var alex = await api.SignInAsync("alex");
        var id = await alex.CreateDocumentAsync();
        (await alex.SaveAsync(id, RichContent, 1)).EnsureSuccessStatusCode();

        var stale = await alex.SaveAsync(id, new { type = "doc", content = new[] { new { type = "paragraph" } } }, 1);

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var current = await alex.GetAsync($"/api/documents/{id}").JsonAsync();
        Assert.True(JsonElement.DeepEquals(RichContent, current.GetProperty("content")));
    }

    [Theory]
    [InlineData("""{"type":"doc","content":[{"type":"script"}]}""")]
    [InlineData("""{"type":"doc","content":[{"type":"paragraph","content":[{"type":"text","text":"x","marks":[{"type":"link"}]}]}]}""")]
    [InlineData("""{"type":"paragraph"}""")]
    [InlineData("""null""")]
    public async Task Content_the_editor_cannot_produce_is_rejected(string content)
    {
        var alex = await api.SignInAsync("alex");
        var id = await alex.CreateDocumentAsync();

        var response = await alex.SaveAsync(id, JsonElement.Parse(content), 1);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rename_needs_a_name(string title)
    {
        var alex = await api.SignInAsync("alex");
        var id = await alex.CreateDocumentAsync("Before");

        var response = await alex.PatchAsJsonAsync($"/api/documents/{id}", new { title });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
