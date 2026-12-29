using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Social.Application.RecommendationSettings;

namespace Social.Api;

// P4: the user is always the signed-in one, so nobody can change another user's choice.
[ApiController]
[Route("api/social/recommendation-settings")]
[Authorize(Roles = "explorer")]
public sealed class RecommendationSettingsController : ControllerBase
{
    private readonly RecommendationSettingsService _settingsService;
    private readonly RecommendationSettingsQueries _settingsQueries;

    public RecommendationSettingsController(
        RecommendationSettingsService settingsService,
        RecommendationSettingsQueries settingsQueries)
    {
        _settingsService = settingsService;
        _settingsQueries = settingsQueries;
    }

    [HttpGet]
    public async Task<ActionResult<RecommendationSettingsDto>> GetMySettings()
    {
        return await _settingsQueries.GetMySettingsAsync(User.GetUserId());
    }

    [HttpPost("opt-out")]
    public async Task<ActionResult> OptOut()
    {
        await _settingsService.OptOutAsync(User.GetUserId());
        return NoContent();
    }

    [HttpPost("opt-in")]
    public async Task<ActionResult> OptIn()
    {
        await _settingsService.OptInAsync(User.GetUserId());
        return NoContent();
    }
}
