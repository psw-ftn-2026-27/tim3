using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.ProfileViewing;

namespace Social.Api;

[ApiController]
[Route("api/social")]
[Authorize(Roles = "explorer")]
public sealed class ProfileViewingController : ControllerBase
{
    private readonly ProfileViewingQueries _viewingQueries;

    public ProfileViewingController(ProfileViewingQueries viewingQueries)
    {
        _viewingQueries = viewingQueries;
    }

    [HttpGet("profiles/{userId:guid}")]
    public async Task<ActionResult<ViewedProfileDto>> GetProfile(Guid userId)
    {
        return await _viewingQueries.GetProfileAsync(userId, User.GetUserId());
    }

    [HttpGet("profiles/{userId:guid}/connection")]
    public async Task<ActionResult<ConnectionDto>> GetConnection(Guid userId)
    {
        return await _viewingQueries.GetConnectionAsync(userId, User.GetUserId());
    }
}
