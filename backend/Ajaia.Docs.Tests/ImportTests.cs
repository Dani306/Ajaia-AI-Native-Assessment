using System.Net;
using System.Text;
using System.Text.Json;
using Ajaia.Docs.Api.Services;

namespace Ajaia.Docs.Tests;

[Collection(nameof(ApiCollection))]
public class ImportTests(ApiFixture api)
{
    [Fact]
    public async Task Markdown_file_becomes_a_formatted_document()
    {
        var alex = await api.SignInAsync("alex");
        const string markdown = """
            # Title
            Some **bold *both*** and `code`.

            1. First
               - Nested

            #### Small heading
            """;

        var imported = await alex.ImportAsync("Team notes.md", Encoding.UTF8.GetBytes(markdown), "text/markdown").JsonAsync();

        Assert.Equal("Team notes", imported.GetProperty("title").GetString());
        var expected = JsonElement.Parse("""
            {"type":"doc","content":[
              {"type":"heading","attrs":{"level":1},"content":[{"type":"text","text":"Title"}]},
              {"type":"paragraph","content":[
                {"type":"text","text":"Some "},
                {"type":"text","text":"bold ","marks":[{"type":"bold"}]},
                {"type":"text","text":"both","marks":[{"type":"bold"},{"type":"italic"}]},
                {"type":"text","text":" and "},
                {"type":"text","text":"code","marks":[{"type":"code"}]},
                {"type":"text","text":"."}]},
              {"type":"orderedList","attrs":{"start":1},"content":[
                {"type":"listItem","content":[
                  {"type":"paragraph","content":[{"type":"text","text":"First"}]},
                  {"type":"bulletList","content":[
                    {"type":"listItem","content":[{"type":"paragraph","content":[{"type":"text","text":"Nested"}]}]}]}]}]},
              {"type":"heading","attrs":{"level":3},"content":[{"type":"text","text":"Small heading"}]}]}
            """);
        Assert.True(JsonElement.DeepEquals(expected, imported.GetProperty("content")), imported.GetProperty("content").ToString());
    }

    [Theory]
    [InlineData("| a | b |\n|---|---|\n| cell | 2 |", "cell")]
    [InlineData("![diagram](https://x.test/d.png)", "Image: diagram (https://x.test/d.png)")]
    [InlineData("[site](https://x.test)", "site (https://x.test)")]
    [InlineData("<div>raw html</div>", "<div>raw html</div>")]
    [InlineData("- [ ] task", "[ ] task")]
    [InlineData("a &amp; b", "&")]
    public void Unsupported_markdown_is_kept_as_text(string markdown, string expected)
    {
        var json = MarkdownConverter.Convert(markdown).ToJsonString();

        DocumentContent.Validate(JsonElement.Parse(json));
        Assert.Contains(expected, AllText(JsonElement.Parse(json)));
    }

    [Fact]
    public async Task Text_file_keeps_paragraphs_and_line_breaks()
    {
        var alex = await api.SignInAsync("alex");

        var imported = await alex.ImportAsync("notes.txt", Encoding.UTF8.GetBytes("One\r\nTwo\r\n\r\n\r\nThree")).JsonAsync();

        var expected = JsonElement.Parse("""
            {"type":"doc","content":[
              {"type":"paragraph","content":[{"type":"text","text":"One"},{"type":"hardBreak"},{"type":"text","text":"Two"}]},
              {"type":"paragraph","content":[{"type":"text","text":"Three"}]}]}
            """);
        Assert.True(JsonElement.DeepEquals(expected, imported.GetProperty("content")), imported.GetProperty("content").ToString());
    }

    public static TheoryData<string, byte[], string, HttpStatusCode> BadFiles => new()
    {
        { "report.pdf", "%PDF"u8.ToArray(), "application/pdf", HttpStatusCode.UnsupportedMediaType },
        { "photo.txt", "text"u8.ToArray(), "image/png", HttpStatusCode.UnsupportedMediaType },
        { "blank.txt", " \n\n "u8.ToArray(), "text/plain", HttpStatusCode.UnprocessableEntity },
        { "none.md", [], "text/markdown", HttpStatusCode.UnprocessableEntity },
        { "binary.txt", [0x50, 0x4B, 0x03, 0x04, 0x00, 0xFF, 0xD8], "text/plain", HttpStatusCode.UnprocessableEntity },
        { "large.txt", Enumerable.Repeat((byte)'a', ImportService.MaxFileBytes + 1).ToArray(), "text/plain", HttpStatusCode.RequestEntityTooLarge },
        { "deep.md", Encoding.UTF8.GetBytes(new string('>', 60) + " x"), "text/markdown", HttpStatusCode.UnprocessableEntity },
        { "deeper.md", Encoding.UTF8.GetBytes(new string('>', 5000) + " x"), "text/markdown", HttpStatusCode.UnprocessableEntity },
    };

    [Theory]
    [MemberData(nameof(BadFiles))]
    public async Task Unusable_files_are_rejected_with_a_reason(string name, byte[] bytes, string type, HttpStatusCode expected)
    {
        var alex = await api.SignInAsync("alex");

        var response = await alex.ImportAsync(name, bytes, type);

        Assert.Equal(expected, response.StatusCode);
        var problem = JsonElement.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("detail").GetString()));
    }

    [Fact]
    public async Task Upload_far_over_the_limit_gets_a_clear_413()
    {
        var alex = await api.SignInAsync("alex");
        var response = await alex.ImportAsync("huge.txt", new byte[3 * ImportService.MaxFileBytes]);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Contains("1 MB", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Imported_nested_quotes_can_be_reopened()
    {
        var alex = await api.SignInAsync("alex");
        var imported = await alex.ImportAsync("quotes.md", Encoding.UTF8.GetBytes(new string('>', 20) + " x")).JsonAsync();
        (await alex.GetAsync($"/api/documents/{imported.GetProperty("id").GetGuid()}")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Long_file_name_is_shortened_without_cutting_an_emoji_in_half()
    {
        var alex = await api.SignInAsync("alex");
        var imported = await alex.ImportAsync(new string('a', 199) + "🚀.txt", "x"u8.ToArray()).JsonAsync();
        Assert.StartsWith(new string('a', 150), imported.GetProperty("title").GetString());
    }

    private static string AllText(JsonElement node)
    {
        if (node.TryGetProperty("text", out var text)) return text.GetString()!;
        return node.TryGetProperty("content", out var children)
            ? string.Concat(children.EnumerateArray().Select(AllText)) : "";
    }
}
