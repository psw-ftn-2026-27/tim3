using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.FollowSuggesting;

namespace Social.Api;

[ApiController]
[Route("api/social/follow-suggestions")]
[Authorize(Roles = "explorer")]
public sealed class FollowSuggestingController : ControllerBase
{
    private readonly FollowSuggestingService _suggestingService;
    private readonly FollowSuggestingQueries _suggestingQueries;

    public FollowSuggestingController(
        FollowSuggestingService suggestingService,
        FollowSuggestingQueries suggestingQueries)
    {
        _suggestingService = suggestingService;
        _suggestingQueries = suggestingQueries;
    }

    [HttpGet]
    public async Task<ActionResult<FollowSuggestionsDto>> GetSuggestions()
    {
        return await _suggestingQueries.GetSuggestionsAsync(User.GetUserId());
    }

    [HttpPost("{userId:guid}/dismiss")]
    public async Task<ActionResult> Dismiss(Guid userId)
    {
        await _suggestingService.DismissAsync(User.GetUserId(), userId);
        return NoContent();
    }
}
