using Ajaia.Docs.Api.Contracts;
using Ajaia.Docs.Api.Infrastructure;
using Ajaia.Docs.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ajaia.Docs.Api.Controllers;

[ApiController]
[Route("api/documents/{documentId:guid}/shares")]
public class SharesController(ShareService shares) : ControllerBase
{
    [HttpGet]
    public Task<List<ShareResponse>> List(Guid documentId, CancellationToken ct) =>
        shares.ListAsync(User.GetUserId(), documentId, ct);

    /// <summary>Gives someone access, or changes the access they already have.</summary>
    [HttpPut("{userId:guid}")]
    public Task<ShareResponse> Set(Guid documentId, Guid userId, ShareRequest request, CancellationToken ct) =>
        shares.SetAsync(User.GetUserId(), documentId, userId, request.Permission!.Value, ct);

    [HttpDelete("{userId:guid}")]
    public async Task<IActionResult> Revoke(Guid documentId, Guid userId, CancellationToken ct)
    {
        await shares.RevokeAsync(User.GetUserId(), documentId, userId, ct);
        return NoContent();
    }
}
