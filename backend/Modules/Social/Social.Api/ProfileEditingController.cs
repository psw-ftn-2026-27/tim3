using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.ProfileEditing;

namespace Social.Api;

[ApiController]
[Route("api/social")]
[Authorize(Roles = "explorer")]
public sealed class ProfileEditingController : ControllerBase
{
    private readonly ProfileEditingService _editingService;
    private readonly ProfileEditingQueries _editingQueries;

    public ProfileEditingController(
        ProfileEditingService editingService,
        ProfileEditingQueries editingQueries)
    {
        _editingService = editingService;
        _editingQueries = editingQueries;
    }

    [HttpGet("profile/identity")]
    public async Task<ActionResult<MyIdentityDto>> GetMyIdentity()
    {
        return await _editingQueries.GetMyIdentityAsync(User.GetUserId());
    }

    [HttpPut("profile/identity")]
    public async Task<ActionResult> UpdateIdentity([FromBody] UpdateIdentityDto request)
    {
        await _editingService.UpdateIdentityAsync(User.GetUserId(), request);
        return NoContent();
    }
}
