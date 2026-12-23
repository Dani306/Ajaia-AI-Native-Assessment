using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Ajaia.Docs.Tests;

[Collection(nameof(ApiCollection))]
public class PermissionTests(ApiFixture api)
{
    private static readonly JsonElement NewContent = JsonElement.Parse(
        """{"type":"doc","content":[{"type":"paragraph","content":[{"type":"text","text":"Edited"}]}]}""");

    [Fact]
    public async Task Stranger_cannot_see_or_touch_a_private_document()
    {
        var alex = await api.SignInAsync("alex");
        var sarah = await api.SignInAsync("sarah");
        var id = await alex.CreateDocumentAsync();
        var url = $"/api/documents/{id}";

        // 404, not 403: the response must not reveal that the document exists.
        Assert.Equal(HttpStatusCode.NotFound, (await sarah.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sarah.PatchAsJsonAsync(url, new { title = "Mine" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sarah.SaveAsync(id, NewContent, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sarah.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sarah.GetAsync($"{url}/shares")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sarah.ShareAsync(id, "james", "editor")).StatusCode);
        Assert.DoesNotContain(id.ToString(), await sarah.GetStringAsync("/api/documents"));
        Assert.True((await alex.GetAsync(url)).IsSuccessStatusCode);
    }

    [Fact]
    public async Task Viewer_can_read_but_not_change_anything()
    {
        var alex = await api.SignInAsync("alex");
        var sarah = await api.SignInAsync("sarah");
        var id = await alex.CreateDocumentAsync("Original");
        (await alex.ShareAsync(id, "sarah", "viewer")).EnsureSuccessStatusCode();

        var seen = await sarah.GetAsync($"/api/documents/{id}").JsonAsync();
        Assert.Equal("viewer", seen.GetProperty("access").GetString());

        Assert.Equal(HttpStatusCode.Forbidden, (await sarah.SaveAsync(id, NewContent, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await sarah.PatchAsJsonAsync($"/api/documents/{id}", new { title = "Changed" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await sarah.DeleteAsync($"/api/documents/{id}")).StatusCode);

        var after = await alex.GetAsync($"/api/documents/{id}").JsonAsync();
        Assert.Equal("Original", after.GetProperty("title").GetString());
        Assert.Equal(1, after.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task Editor_can_change_content_but_not_delete_or_share()
    {
        var alex = await api.SignInAsync("alex");
        var sarah = await api.SignInAsync("sarah");
        var id = await alex.CreateDocumentAsync();
        (await alex.ShareAsync(id, "sarah", "editor")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.OK, (await sarah.SaveAsync(id, NewContent, 1)).StatusCode);
        var seenByOwner = await alex.GetAsync($"/api/documents/{id}").JsonAsync();
        Assert.True(JsonElement.DeepEquals(NewContent, seenByOwner.GetProperty("content")));

        Assert.Equal(HttpStatusCode.Forbidden, (await sarah.DeleteAsync($"/api/documents/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await sarah.ShareAsync(id, "james", "viewer")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await sarah.GetAsync($"/api/documents/{id}/shares")).StatusCode);
    }

    [Fact]
    public async Task Owner_can_change_and_revoke_access_with_immediate_effect()
    {
        var alex = await api.SignInAsync("alex");
        var james = await api.SignInAsync("james");
        var id = await alex.CreateDocumentAsync();
        (await alex.ShareAsync(id, "james", "editor")).EnsureSuccessStatusCode();
        (await alex.ShareAsync(id, "james", "viewer")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Forbidden, (await james.SaveAsync(id, NewContent, 1)).StatusCode);
        var shares = await alex.GetAsync($"/api/documents/{id}/shares").JsonAsync();
        var share = Assert.Single(shares.EnumerateArray());

        var userId = share.GetProperty("user").GetProperty("id").GetGuid();
        (await alex.DeleteAsync($"/api/documents/{id}/shares/{userId}")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await james.GetAsync($"/api/documents/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await james.SaveAsync(id, NewContent, 1)).StatusCode);
        Assert.DoesNotContain(id.ToString(), await james.GetStringAsync("/api/documents"));
    }

    [Fact]
    public async Task Invalid_shares_are_rejected()
    {
        var alex = await api.SignInAsync("alex");
        var id = await alex.CreateDocumentAsync();
        var me = (await alex.GetAsync("/api/auth/me").JsonAsync()).GetProperty("id").GetGuid();

        foreach (var permission in new[] { "owner", "", "1", "viewer,editor" })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await alex.ShareAsync(id, "sarah", permission)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.BadRequest,
            (await alex.PutAsJsonAsync($"/api/documents/{id}/shares/{me}", new { permission = "editor" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await alex.PutAsJsonAsync($"/api/documents/{id}/shares/{Guid.NewGuid()}", new { permission = "editor" })).StatusCode);
    }

    [Fact]
    public async Task Deleting_a_shared_document_removes_it_for_everyone()
    {
        var alex = await api.SignInAsync("alex");
        var sarah = await api.SignInAsync("sarah");
        var id = await alex.CreateDocumentAsync();
        (await alex.ShareAsync(id, "sarah", "editor")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NoContent, (await alex.DeleteAsync($"/api/documents/{id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await sarah.GetAsync($"/api/documents/{id}")).StatusCode);
    }
}
