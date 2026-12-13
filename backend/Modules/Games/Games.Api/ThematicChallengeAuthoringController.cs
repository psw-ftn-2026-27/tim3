using Games.Application.ThematicChallengeAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Route("api/games/thematic-challenges")]
[Authorize(Roles = "administrator")]
public sealed class ThematicChallengeAuthoringController : ControllerBase
{
    private readonly ThematicChallengeAuthoringService _authoringService;
    private readonly ThematicChallengeAuthoringQueries _authoringQueries;

    public ThematicChallengeAuthoringController(
        ThematicChallengeAuthoringService authoringService,
        ThematicChallengeAuthoringQueries authoringQueries)
    {
        _authoringService = authoringService;
        _authoringQueries = authoringQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<ThematicChallengeSummaryDto>>> GetAll(
        [FromQuery] ThematicChallengeFilterDto filter, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _authoringQueries.GetAllAsync(filter, page, pageSize);
    }

    [HttpGet("current")]
    public async Task<ActionResult<CurrentThematicChallengesDto>> GetCurrent()
    {
        return await _authoringQueries.GetCurrentAsync();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ThematicChallengeDto>> GetById(Guid id)
    {
        return await _authoringQueries.GetByIdAsync(id);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateThematicChallengeDto dto)
    {
        return await _authoringService.CreateAsync(dto);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, UpdateThematicChallengeDto dto)
    {
        await _authoringService.UpdateAsync(id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        await _authoringService.DeleteAsync(id);
        return NoContent();
    }
}
