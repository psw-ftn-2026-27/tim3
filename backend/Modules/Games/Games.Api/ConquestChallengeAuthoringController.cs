using Games.Application.ConquestChallengeAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Games.Api;

[ApiController]
[Route("api/games/conquest")]
[Authorize(Roles = "administrator")]
public sealed class ConquestChallengeAuthoringController : ControllerBase
{
    private readonly ConquestChallengeAuthoringService _authoringService;
    private readonly ConquestChallengeAuthoringQueries _authoringQueries;

    public ConquestChallengeAuthoringController(
        ConquestChallengeAuthoringService authoringService,
        ConquestChallengeAuthoringQueries authoringQueries)
    {
        _authoringService = authoringService;
        _authoringQueries = authoringQueries;
    }

    [HttpGet]
    public async Task<ActionResult<ConquestOverviewDto>> GetOverview()
    {
        return await _authoringQueries.GetConquestOverviewAsync();
    }

    [HttpGet("quizzes/{id:guid}")]
    public async Task<ActionResult<QuizConquestDto>> GetQuiz(Guid id)
    {
        return await _authoringQueries.GetQuizConquestAsync(id);
    }

    [HttpPut("quizzes/{id:guid}")]
    public async Task<ActionResult> UseQuiz(Guid id)
    {
        await _authoringService.UseQuizForConquestAsync(id);
        return NoContent();
    }

    [HttpDelete("quizzes/{id:guid}")]
    public async Task<ActionResult> RemoveQuiz(Guid id)
    {
        await _authoringService.RemoveQuizFromConquestAsync(id);
        return NoContent();
    }

    [HttpGet("location-challenges/{id:guid}")]
    public async Task<ActionResult<LocationChallengeConquestDto>> GetLocationChallenge(Guid id)
    {
        return await _authoringQueries.GetLocationChallengeConquestAsync(id);
    }

    [HttpPut("location-challenges/{id:guid}")]
    public async Task<ActionResult> UseLocationChallenge(Guid id)
    {
        await _authoringService.UseLocationChallengeForConquestAsync(id);
        return NoContent();
    }

    [HttpDelete("location-challenges/{id:guid}")]
    public async Task<ActionResult> RemoveLocationChallenge(Guid id)
    {
        await _authoringService.RemoveLocationChallengeFromConquestAsync(id);
        return NoContent();
    }
}
