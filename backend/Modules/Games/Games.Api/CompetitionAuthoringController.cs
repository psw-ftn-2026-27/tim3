using Games.Application.CompetitionAuthoring;
using Games.Application.Competitions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain;

namespace Games.Api;

[ApiController]
[Route("api/games/competitions")]
[Authorize(Roles = "administrator")]
public sealed class CompetitionAuthoringController : ControllerBase
{
    private readonly CompetitionAuthoringService _authoringService;
    private readonly CompetitionAuthoringQueries _authoringQueries;

    public CompetitionAuthoringController(
        CompetitionAuthoringService authoringService,
        CompetitionAuthoringQueries authoringQueries)
    {
        _authoringService = authoringService;
        _authoringQueries = authoringQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<CompetitionSummaryDto>>> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _authoringQueries.GetAllAsync(page, pageSize);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CompetitionDto>> GetById(Guid id)
    {
        return await _authoringQueries.GetByIdAsync(id);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateCompetitionDto dto)
    {
        return await _authoringService.CreateAsync(dto);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Edit(Guid id, EditCompetitionDto dto)
    {
        await _authoringService.EditAsync(id, dto);
        return NoContent();
    }
}
