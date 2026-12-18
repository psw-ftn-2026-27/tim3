using Games.Application.PersonalGoals;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/personal-goals")]
[Authorize(Roles = "explorer")]
public sealed class PersonalGoalsController : ControllerBase
{
    private readonly PersonalGoalsService _personalGoalsService;
    private readonly PersonalGoalsQueries _personalGoalsQueries;

    public PersonalGoalsController(PersonalGoalsService personalGoalsService, PersonalGoalsQueries personalGoalsQueries)
    {
        _personalGoalsService = personalGoalsService;
        _personalGoalsQueries = personalGoalsQueries;
    }

    [HttpGet]
    public async Task<ActionResult<PersonalGoalsDto>> GetGoals()
    {
        return await _personalGoalsQueries.GetGoalsAsync(User.GetUserId());
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateGoal(CreateGoalDto dto)
    {
        return await _personalGoalsService.CreateGoalAsync(User.GetUserId(), dto);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> EditGoal(Guid id, EditGoalDto dto)
    {
        await _personalGoalsService.EditGoalAsync(User.GetUserId(), id, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> DeleteGoal(Guid id)
    {
        await _personalGoalsService.DeleteGoalAsync(User.GetUserId(), id);
        return NoContent();
    }
}
