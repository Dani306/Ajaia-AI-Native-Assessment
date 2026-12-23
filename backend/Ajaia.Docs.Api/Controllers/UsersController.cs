using Ajaia.Docs.Api.Contracts;
using Ajaia.Docs.Api.Infrastructure;
using Ajaia.Docs.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ajaia.Docs.Api.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(ShareService shares) : ControllerBase
{
    /// <summary>Everyone except the current user, for the share dialog.</summary>
    [HttpGet]
    public Task<List<UserResponse>> List(CancellationToken ct) => shares.ListOtherUsersAsync(User.GetUserId(), ct);
}
