using Ajaia.Docs.Api.Contracts;
using Ajaia.Docs.Api.Infrastructure;
using Ajaia.Docs.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ajaia.Docs.Api.Controllers;

[ApiController]
[Route("api/documents")]
public class DocumentsController(DocumentService documents, ImportService imports) : ControllerBase
{
    /// <summary>Documents the user owns or has been given access to, most recently changed first.</summary>
    [HttpGet]
    public Task<List<DocumentSummary>> List(CancellationToken ct) => documents.ListAsync(User.GetUserId(), ct);

    [HttpGet("{id:guid}")]
    public Task<DocumentResponse> Get(Guid id, CancellationToken ct) => documents.GetAsync(User.GetUserId(), id, ct);

    [HttpPost]
    [RequestSizeLimit(4 * DocumentContent.MaxLength)]
    public async Task<IActionResult> Create(CreateDocumentRequest request, CancellationToken ct)
    {
        var content = request.Content is { } given ? DocumentContent.Validate(given) : DocumentContent.Empty;
        var created = await documents.CreateAsync(User.GetUserId(), request.Title, content, ct);
        return Created($"/api/documents/{created.Id}", created);
    }

    /// <summary>Creates a document from a .txt or .md file of up to 1 MB.</summary>
    [HttpPost("import")]
    [RequestSizeLimit(2 * ImportService.MaxFileBytes), MaxUpload(2 * ImportService.MaxFileBytes)]
    public async Task<IActionResult> Import(IFormFile file, CancellationToken ct)
    {
        var created = await imports.ImportAsync(User.GetUserId(), file, ct);
        return Created($"/api/documents/{created.Id}", created);
    }

    [HttpPatch("{id:guid}")]
    public Task<DocumentSummary> Rename(Guid id, RenameDocumentRequest request, CancellationToken ct) =>
        documents.RenameAsync(User.GetUserId(), id, request.Title, ct);

    /// <summary>Returns 409 if the document changed since baseVersion.</summary>
    [HttpPut("{id:guid}/content")]
    [RequestSizeLimit(4 * DocumentContent.MaxLength)]
    public Task<SaveContentResponse> SaveContent(Guid id, SaveContentRequest request, CancellationToken ct) =>
        documents.SaveContentAsync(User.GetUserId(), id, DocumentContent.Validate(request.Content), request.BaseVersion, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await documents.DeleteAsync(User.GetUserId(), id, ct);
        return NoContent();
    }
}
