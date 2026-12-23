using System.Text.Json;
using Ajaia.Docs.Api.Infrastructure;

namespace Ajaia.Docs.Api.Services;

/// <summary>
/// Checks that content is a TipTap document made only of what the editor supports,
/// so a hand-written request can't store something that breaks or attacks a reader.
/// </summary>
public static class DocumentContent
{
    public const string Empty = """{"type":"doc","content":[{"type":"paragraph"}]}""";
    public const int MaxLength = 2_000_000;
    // Each level is two levels of JSON, and System.Text.Json stops at 64.
    private const int MaxDepth = 25;

    private static readonly HashSet<string> BlockTypes =
        ["paragraph", "heading", "bulletList", "orderedList", "listItem", "blockquote", "codeBlock", "horizontalRule"];
    private static readonly HashSet<string> MarkTypes = ["bold", "italic", "underline", "strike", "code"];
    private static readonly HashSet<string> Alignments = ["left", "center", "right", "justify"];

    /// <summary>Returns the JSON to store, or throws a 400.</summary>
    public static string Validate(JsonElement content)
    {
        if (content.ValueKind != JsonValueKind.Object || TypeOf(content) != "doc"
            || !content.TryGetProperty("content", out _))
        {
            throw Invalid();
        }
        CheckChildren(content, depth: 0);

        var json = content.GetRawText();
        if (json.Length > MaxLength)
        {
            throw new ApiException(StatusCodes.Status413PayloadTooLarge, "This document is too large to save.");
        }
        // PostgreSQL's jsonb type can't hold the null character.
        if (json.Contains("\\u0000")) throw Invalid();
        return json;
    }

    private static void CheckChildren(JsonElement parent, int depth)
    {
        if (depth > MaxDepth) throw Invalid();
        if (!parent.TryGetProperty("content", out var children)) return;
        if (children.ValueKind != JsonValueKind.Array) throw Invalid();

        foreach (var node in children.EnumerateArray())
        {
            var type = TypeOf(node);
            if (type == "text") CheckText(node);
            else if (type == "hardBreak") continue;
            else if (type is not null && BlockTypes.Contains(type))
            {
                CheckAttributes(type, node);
                CheckChildren(node, depth + 1);
            }
            else throw Invalid();
        }
    }

    private static void CheckText(JsonElement node)
    {
        if (!node.TryGetProperty("text", out var text) || text.ValueKind != JsonValueKind.String
            || text.GetString()!.Length == 0)
        {
            throw Invalid();
        }
        if (!node.TryGetProperty("marks", out var marks)) return;
        if (marks.ValueKind != JsonValueKind.Array
            || marks.EnumerateArray().Any(m => TypeOf(m) is not { } type || !MarkTypes.Contains(type)))
        {
            throw Invalid();
        }
    }

    private static void CheckAttributes(string type, JsonElement node)
    {
        var hasAttributes = node.TryGetProperty("attrs", out var attrs) && attrs.ValueKind == JsonValueKind.Object;
        if (type == "heading")
        {
            if (!hasAttributes || !attrs.TryGetProperty("level", out var level)
                || level.ValueKind != JsonValueKind.Number || !level.TryGetInt32(out var value) || value is < 1 or > 3)
            {
                throw Invalid();
            }
        }
        if (hasAttributes && attrs.TryGetProperty("textAlign", out var align) && align.ValueKind != JsonValueKind.Null
            && (align.ValueKind != JsonValueKind.String || !Alignments.Contains(align.GetString()!)))
        {
            throw Invalid();
        }
    }

    private static string? TypeOf(JsonElement node) =>
        node.ValueKind == JsonValueKind.Object && node.TryGetProperty("type", out var type)
        && type.ValueKind == JsonValueKind.String ? type.GetString() : null;

    private static ApiException Invalid() =>
        new(StatusCodes.Status400BadRequest, "The document content is not valid.");
}
