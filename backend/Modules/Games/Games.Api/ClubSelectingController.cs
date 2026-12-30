using Games.Application.ClubSelecting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Games.Api;

[ApiController]
[Route("api/games/club-selection")]
[Authorize(Roles = "explorer")]
public sealed class ClubSelectingController : ControllerBase
{
    private readonly ClubSelectingService _clubSelectingService;
    private readonly ClubSelectingQueries _clubSelectingQueries;

    public ClubSelectingController(ClubSelectingService clubSelectingService, ClubSelectingQueries clubSelectingQueries)
    {
        _clubSelectingService = clubSelectingService;
        _clubSelectingQueries = clubSelectingQueries;
    }

    [HttpGet]
    public async Task<ActionResult<ClubSelectionDto>> GetSelection()
    {
        return await _clubSelectingQueries.GetSelectionAsync(User.GetUserId());
    }

    [HttpPut]
    public async Task<ActionResult> SelectClub(SelectClubDto dto)
    {
        await _clubSelectingService.SelectClubAsync(User.GetUserId(), dto.ClubId);
        return NoContent();
    }
}
