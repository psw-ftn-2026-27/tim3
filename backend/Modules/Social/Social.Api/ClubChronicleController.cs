using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;
using Shared.Domain;
using Social.Application.ClubChronicle;

namespace Social.Api;

[ApiController]
[Route("api/social/clubs")]
[Authorize]
public sealed class ClubChronicleController : ControllerBase
{
    private readonly ClubChronicleService _chronicleService;
    private readonly ClubChronicleQueries _chronicleQueries;

    public ClubChronicleController(
        ClubChronicleService chronicleService,
        ClubChronicleQueries chronicleQueries)
    {
        _chronicleService = chronicleService;
        _chronicleQueries = chronicleQueries;
    }

    [HttpGet("{id:guid}/chronicle")]
    public async Task<ActionResult<PageResult<ChronicleEntryDto>>> GetChronicle(Guid id, [FromQuery] ChronicleFilterDto filter,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return await _chronicleQueries.GetChronicleAsync(id, filter, page, pageSize);
    }

    [HttpGet("{id:guid}/chronicle/months")]
    public async Task<ActionResult<List<ChronicleMonthDto>>> GetMonths(Guid id)
    {
        return await _chronicleQueries.GetMonthsAsync(id);
    }

    [HttpGet("{id:guid}/chronicle/{entryId:guid}")]
    public async Task<ActionResult<ChronicleEntryDto>> GetEntry(Guid id, Guid entryId)
    {
        return await _chronicleQueries.GetEntryAsync(id, entryId);
    }

    [HttpPost("{id:guid}/chronicle")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult<Guid>> RecordEntry(Guid id, RecordChronicleEntryDto dto)
    {
        return await _chronicleService.RecordEntryAsync(User.GetUserId(), id, dto);
    }

    [HttpPut("{id:guid}/chronicle/{entryId:guid}")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult> EditEntry(Guid id, Guid entryId, EditChronicleEntryDto dto)
    {
        await _chronicleService.EditEntryAsync(User.GetUserId(), id, entryId, dto);
        return NoContent();
    }

    [HttpDelete("{id:guid}/chronicle/{entryId:guid}")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult> DeleteEntry(Guid id, Guid entryId)
    {
        await _chronicleService.DeleteEntryAsync(User.GetUserId(), id, entryId);
        return NoContent();
    }

    [HttpDelete("{id:guid}/chronicle/{entryId:guid}/participants")]
    [Authorize(Roles = "explorer")]
    public async Task<ActionResult> RemoveMeFromEntry(Guid id, Guid entryId)
    {
        await _chronicleService.RemoveMeFromEntryAsync(User.GetUserId(), id, entryId);
        return NoContent();
    }
}
