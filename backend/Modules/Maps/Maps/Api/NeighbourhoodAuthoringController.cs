using Maps.Core.NeighbourhoodAuthoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Maps.Api;

[ApiController]
[Route("api/maps/neighbourhoods")]
[Authorize]
public sealed class NeighbourhoodAuthoringController : ControllerBase
{
    private readonly NeighbourhoodAuthoringService _service;
    private readonly NeighbourhoodAuthoringQueries _queries;

    public NeighbourhoodAuthoringController(
        NeighbourhoodAuthoringService service,
        NeighbourhoodAuthoringQueries queries)
    {
        _service = service;
        _queries = queries;
    }

    [HttpGet]
    public async Task<ActionResult<List<NeighbourhoodDto>>> GetNeighbourhoods()
    {
        return await _queries.GetAllAsync();
    }

    [HttpPost]
    [Authorize(Roles = "administrator")]
    public async Task<ActionResult<Guid>> AddNeighbourhood(SaveNeighbourhoodDto dto)
    {
        var neighbourhoodId = await _service.AddAsync(dto);
        return CreatedAtAction(nameof(GetNeighbourhoods), neighbourhoodId);
    }

    [HttpPut("{neighbourhoodId:guid}")]
    [Authorize(Roles = "administrator")]
    public async Task<ActionResult> ChangeNeighbourhood(Guid neighbourhoodId, SaveNeighbourhoodDto dto)
    {
        await _service.ChangeAsync(neighbourhoodId, dto);
        return NoContent();
    }

    [HttpDelete("{neighbourhoodId:guid}")]
    [Authorize(Roles = "administrator")]
    public async Task<ActionResult> DeleteNeighbourhood(Guid neighbourhoodId)
    {
        await _service.DeleteAsync(neighbourhoodId);
        return NoContent();
    }
}
