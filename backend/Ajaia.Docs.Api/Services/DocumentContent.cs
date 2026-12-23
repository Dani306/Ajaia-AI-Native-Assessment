using System.Text.Json;
using Ajaia.Docs.Api.Infrastructure;

namespace Ajaia.Docs.Api.Services;

/// <summary>
/// Checks that content is a TipTap document exactly as the editor writes it: known nodes, in the
/// places the editor allows, with known properties. A hand-written request therefore can't store
/// something that breaks or attacks a reader. Keep in step with the frontend's extensions.ts.
/// </summary>
public static class DocumentContent
{
    public const string Empty = """{"type":"doc","content":[{"type":"paragraph"}]}""";
    public const int MaxLength = 2_000_000;

    /// <summary>For reading and writing requests: enough for <see cref="MaxDepth"/>, which uses two levels of JSON each.</summary>
    public const int MaxJsonDepth = 64;
    private const int MaxDepth = 25;

    private static readonly HashSet<string> MarkTypes = ["bold", "italic", "underline", "strike", "code"];
    private static readonly HashSet<string> Alignments = ["left", "center", "right", "justify"];

    /// <summary>Returns the JSON to store, or throws a 400.</summary>
    public static string Validate(JsonElement content)
    {
        try
        {
            Require(TypeOf(content) == "doc");
            CheckProperties(content, "type", "content");
            CheckChildren(content, "doc", depth: 0);
        }
        catch (InvalidOperationException) // text that isn't valid Unicode, such as half an emoji
        {
            throw Invalid();
        }

        var json = content.GetRawText();
        if (json.Length > MaxLength)
        {
            throw new ApiException(StatusCodes.Status413PayloadTooLarge, "This document is too large to save.");
        }
        return json;
    }

    private static void CheckChildren(JsonElement parent, string parentType, int depth)
    {
        Require(depth <= MaxDepth);
        if (!parent.TryGetProperty("content", out var children))
        {
            Require(parentType is "paragraph" or "heading" or "codeBlock" or "horizontalRule");
            return;
        }
        Require(children.ValueKind == JsonValueKind.Array);
        Require(children.GetArrayLength() > 0 || parentType is "paragraph" or "heading" or "codeBlock");

        var isFirst = true;
        foreach (var node in children.EnumerateArray())
        {
            var type = TypeOf(node);
            Require(type is not null && IsAllowedIn(parentType, type, isFirst));
            isFirst = false;

            if (type == "text")
            {
                CheckProperties(node, "type", "text", "marks");
                Require(node.TryGetProperty("text", out var text) && IsText(text) && text.GetString()!.Length > 0);
                CheckMarks(node);
            }
            else if (type == "hardBreak")
            {
                CheckProperties(node, "type", "marks");
                CheckMarks(node);
            }
            else
            {
                CheckProperties(node, "type", "attrs", "content");
                CheckAttributes(type!, node);
                CheckChildren(node, type!, depth + 1);
            }
        }
    }

    private static bool IsAllowedIn(string parent, string child, bool isFirst) => parent switch
    {
        "doc" or "blockquote" => IsBlock(child),
        "listItem" => isFirst ? child == "paragraph" : IsBlock(child),
        "bulletList" or "orderedList" => child == "listItem",
        "paragraph" or "heading" => child is "text" or "hardBreak",
        "codeBlock" => child == "text",
        _ => false,
    };

    private static bool IsBlock(string type) => type is "paragraph" or "heading" or "bulletList" or "orderedList"
        or "blockquote" or "codeBlock" or "horizontalRule";

    private static void CheckMarks(JsonElement node)
    {
        if (!node.TryGetProperty("marks", out var marks)) return;
        Require(marks.ValueKind == JsonValueKind.Array);
        foreach (var mark in marks.EnumerateArray())
        {
            Require(TypeOf(mark) is { } type && MarkTypes.Contains(type));
            CheckProperties(mark, "type");
        }
    }

    private static void CheckAttributes(string type, JsonElement node)
    {
        if (!node.TryGetProperty("attrs", out var attrs))
        {
            Require(type != "heading"); // a heading needs its level
            return;
        }
        Require(attrs.ValueKind == JsonValueKind.Object);
        Require(type != "heading" || attrs.TryGetProperty("level", out _));

        foreach (var attribute in attrs.EnumerateObject())
        {
            var value = attribute.Value;
            Require((type, attribute.Name) switch
            {
                ("heading", "level") => IsInteger(value, out var level) && level is >= 1 and <= 3,
                ("orderedList", "start") => IsInteger(value, out _),
                ("paragraph" or "heading", "textAlign") =>
                    value.ValueKind == JsonValueKind.Null || (IsText(value) && Alignments.Contains(value.GetString()!)),
                ("orderedList", "type") or ("codeBlock", "language") =>
                    value.ValueKind == JsonValueKind.Null || (IsText(value) && value.GetString()!.Length <= 50),
                _ => false,
            });
        }
    }

    private static void CheckProperties(JsonElement node, params ReadOnlySpan<string> allowed)
    {
        foreach (var property in node.EnumerateObject()) Require(allowed.Contains(property.Name));
    }

    private static string? TypeOf(JsonElement node) =>
        node.ValueKind == JsonValueKind.Object && node.TryGetProperty("type", out var type)
        && type.ValueKind == JsonValueKind.String ? type.GetString() : null;

    /// <summary>PostgreSQL can't store the null character.</summary>
    private static bool IsText(JsonElement value) =>
        value.ValueKind == JsonValueKind.String && !value.GetString()!.Contains('\0');

    private static bool IsInteger(JsonElement value, out int number)
    {
        number = 0;
        return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out number);
    }

    private static void Require(bool isValid)
    {
        if (!isValid) throw Invalid();
    }

    private static ApiException Invalid() =>
        new(StatusCodes.Status400BadRequest, "The document content is not valid.");
}
