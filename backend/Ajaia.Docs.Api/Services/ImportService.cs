using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Ajaia.Docs.Api.Contracts;
using Ajaia.Docs.Api.Data;
using Ajaia.Docs.Api.Infrastructure;

namespace Ajaia.Docs.Api.Services;

/// <summary>Turns an uploaded .txt or .md file into a new document.</summary>
public partial class ImportService(DocumentService documents)
{
    public const int MaxFileBytes = 1024 * 1024;

    public async Task<DocumentResponse> ImportAsync(Guid userId, IFormFile file, CancellationToken ct)
    {
        var fileName = Path.GetFileName(file.FileName);
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is not (".txt" or ".md") || !IsTextType(file.ContentType))
        {
            throw new ApiException(StatusCodes.Status415UnsupportedMediaType, "Only .txt and .md files can be imported.");
        }
        if (file.Length > MaxFileBytes)
        {
            throw new ApiException(StatusCodes.Status413PayloadTooLarge, "Files can be up to 1 MB.");
        }

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var text = Decode(buffer.ToArray()).ReplaceLineEndings("\n");
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ApiException(StatusCodes.Status422UnprocessableEntity, "This file is empty.");
        }

        var content = ToContent(text, isMarkdown: extension == ".md");
        return await documents.CreateAsync(userId, TitleFrom(fileName), content, ct);
    }

    /// <summary>Blank lines separate paragraphs; other line breaks are kept inside them.</summary>
    private static JsonObject FromPlainText(string text) =>
        MarkdownConverter.Node("doc", [.. BlankLines().Split(text.Trim('\n'))
            .Where(block => block.Length > 0)
            .Select(block => MarkdownConverter.Node("paragraph", MarkdownConverter.TextWithLineBreaks(block)))]);

    private static string TitleFrom(string fileName)
    {
        var title = string.Concat(Path.GetFileNameWithoutExtension(fileName).Where(c => !char.IsControl(c))).Trim();
        if (title.Length <= AppDbContext.MaxTitleLength) return title;
        var end = AppDbContext.MaxTitleLength;
        return title[..(char.IsHighSurrogate(title[end - 1]) ? end - 1 : end)]; // never half an emoji
    }

    private static string ToContent(string text, bool isMarkdown)
    {
        try
        {
            var content = isMarkdown ? MarkdownConverter.Convert(text) : FromPlainText(text);
            return DocumentContent.Validate(JsonElement.Parse(content.ToJsonString()));
        }
        // Markdig, System.Text.Json and DocumentContent each have their own nesting limit.
        catch (Exception e) when (e is ArgumentException or JsonException
            or ApiException { StatusCode: StatusCodes.Status400BadRequest })
        {
            throw new ApiException(StatusCodes.Status422UnprocessableEntity,
                "This file's structure is too deeply nested to import.");
        }
    }

    /// <summary>Browsers report .md files inconsistently, so this only rejects clearly wrong types.</summary>
    private static bool IsTextType(string? contentType) =>
        string.IsNullOrEmpty(contentType)
        || contentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
        || contentType.StartsWith("application/octet-stream", StringComparison.OrdinalIgnoreCase)
        || contentType.Contains("markdown", StringComparison.OrdinalIgnoreCase);

    private static string Decode(byte[] bytes)
    {
        try
        {
            string text = bytes switch
            {
                [0xFF, 0xFE, ..] => new UnicodeEncoding(false, true, true).GetString(bytes.AsSpan(2)),
                [0xFE, 0xFF, ..] => new UnicodeEncoding(true, true, true).GetString(bytes.AsSpan(2)),
                [0xEF, 0xBB, 0xBF, ..] => new UTF8Encoding(true, true).GetString(bytes.AsSpan(3)),
                _ => new UTF8Encoding(false, true).GetString(bytes),
            };
            if (!text.Contains('\0')) return text;
        }
        catch (DecoderFallbackException)
        {
            // Falls through to the same message: either way it isn't readable text.
        }
        throw new ApiException(StatusCodes.Status422UnprocessableEntity,
            "This file isn't readable text. Save it with UTF-8 encoding and try again.");
    }

    [GeneratedRegex(@"\n(?:[ \t]*\n)+")]
    private static partial Regex BlankLines();
}
