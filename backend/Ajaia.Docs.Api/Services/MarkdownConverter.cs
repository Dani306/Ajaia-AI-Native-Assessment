using System.Text.Json.Nodes;
using Markdig;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Ajaia.Docs.Api.Services;

/// <summary>
/// Converts Markdown to the editor's document format. Things the editor has no equivalent
/// for (tables, images, links, raw HTML) are kept as readable text, never dropped.
/// </summary>
public static class MarkdownConverter
{
    private static readonly MarkdownPipeline Pipeline =
        new MarkdownPipelineBuilder().UseEmphasisExtras(EmphasisExtraOptions.Strikethrough).Build();

    public static JsonObject Convert(string markdown) =>
        Node("doc", AtLeastOneParagraph(Blocks(Markdown.Parse(markdown, Pipeline), markdown)));

    private static List<JsonNode> Blocks(ContainerBlock container, string source)
    {
        var nodes = new List<JsonNode>();
        foreach (var block in container)
        {
            switch (block)
            {
                case HeadingBlock heading: // the editor has three heading levels
                    nodes.Add(Node("heading", Inlines(heading.Inline),
                        new JsonObject { ["level"] = Math.Min(heading.Level, 3) }));
                    break;
                case ParagraphBlock paragraph:
                    var isTable = source.AsSpan(paragraph.Span.Start, paragraph.Span.Length).TrimStart().StartsWith("|");
                    nodes.Add(Node("paragraph", Inlines(paragraph.Inline, keepLineBreaks: isTable)));
                    break;
                case ListBlock list:
                    var items = list.OfType<ListItemBlock>()
                        .Select(JsonNode (item) => Node("listItem", StartingWithParagraph(Blocks(item, source))))
                        .ToList();
                    nodes.Add(list.IsOrdered
                        ? Node("orderedList", items, new JsonObject
                        {
                            ["start"] = int.TryParse(list.OrderedStart, out var start) ? start : 1,
                        })
                        : Node("bulletList", items));
                    break;
                case QuoteBlock quote:
                    nodes.Add(Node("blockquote", AtLeastOneParagraph(Blocks(quote, source))));
                    break;
                case CodeBlock code:
                    nodes.Add(Node("codeBlock", Text(code.Lines.ToString())));
                    break;
                case ThematicBreakBlock:
                    nodes.Add(new JsonObject { ["type"] = "horizontalRule" });
                    break;
                case HtmlBlock html:
                    nodes.Add(Node("paragraph", TextWithLineBreaks(html.Lines.ToString())));
                    break;
                case LinkReferenceDefinitionGroup:
                    break; // the addresses are written out where the links are used
                case ContainerBlock other:
                    nodes.AddRange(Blocks(other, source));
                    break;
            }
        }
        return nodes;
    }

    private static List<JsonNode> Inlines(ContainerInline? container, bool keepLineBreaks = false)
    {
        var nodes = new List<JsonNode>();
        if (container is not null) AddInlines(container, [], keepLineBreaks, nodes);
        return nodes;
    }

    private static void AddInlines(ContainerInline container, string[] marks, bool keepLineBreaks, List<JsonNode> nodes)
    {
        foreach (var inline in container)
        {
            switch (inline)
            {
                case LiteralInline literal:
                    nodes.AddRange(Text(literal.Content.ToString(), marks));
                    break;
                case CodeInline code: // the editor doesn't combine code with other formatting
                    nodes.AddRange(Text(code.Content, ["code"]));
                    break;
                case LineBreakInline lineBreak:
                    if (lineBreak.IsHard || keepLineBreaks) nodes.Add(new JsonObject { ["type"] = "hardBreak" });
                    else nodes.AddRange(Text(" ", marks));
                    break;
                case EmphasisInline emphasis:
                    var mark = emphasis.DelimiterChar == '~' ? "strike" : emphasis.DelimiterCount >= 2 ? "bold" : "italic";
                    AddInlines(emphasis, marks.Contains(mark) ? marks : [.. marks, mark], keepLineBreaks, nodes);
                    break;
                case LinkInline link:
                    if (link.IsImage) nodes.AddRange(Text("Image: ", marks));
                    AddInlines(link, marks, keepLineBreaks, nodes);
                    if (!string.IsNullOrEmpty(link.Url)) nodes.AddRange(Text($" ({link.Url})", marks));
                    break;
                case AutolinkInline autolink:
                    nodes.AddRange(Text(autolink.Url, marks));
                    break;
                case HtmlEntityInline entity:
                    nodes.AddRange(Text(entity.Transcoded.ToString(), marks));
                    break;
                case HtmlInline html:
                    nodes.AddRange(Text(html.Tag, marks));
                    break;
                case ContainerInline other:
                    AddInlines(other, marks, keepLineBreaks, nodes);
                    break;
            }
        }
    }

    /// <summary>The editor requires every list item to begin with a paragraph.</summary>
    private static List<JsonNode> StartingWithParagraph(List<JsonNode> blocks)
    {
        if (blocks.Count == 0 || blocks[0]["type"]!.GetValue<string>() != "paragraph")
        {
            blocks.Insert(0, Node("paragraph", []));
        }
        return blocks;
    }

    private static List<JsonNode> AtLeastOneParagraph(List<JsonNode> blocks) =>
        blocks.Count > 0 ? blocks : [Node("paragraph", [])];

    /// <summary>Plain text where each new line stays a new line.</summary>
    public static List<JsonNode> TextWithLineBreaks(string text)
    {
        var nodes = new List<JsonNode>();
        foreach (var (index, line) in text.Split('\n').Index())
        {
            if (index > 0) nodes.Add(new JsonObject { ["type"] = "hardBreak" });
            nodes.AddRange(Text(line));
        }
        return nodes;
    }

    /// <summary>Zero or one text node: the editor doesn't allow empty ones.</summary>
    private static List<JsonNode> Text(string text, params string[] marks)
    {
        if (text.Length == 0) return [];
        var node = new JsonObject { ["type"] = "text", ["text"] = text };
        if (marks.Length > 0)
        {
            node["marks"] = new JsonArray([.. marks.Select(m => new JsonObject { ["type"] = m })]);
        }
        return [node];
    }

    public static JsonObject Node(string type, List<JsonNode> content, JsonObject? attrs = null)
    {
        var node = new JsonObject { ["type"] = type };
        if (attrs is not null) node["attrs"] = attrs;
        if (content.Count > 0) node["content"] = new JsonArray([.. content]);
        return node;
    }
}
