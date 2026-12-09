using Administration.Core.CacheAdministration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Administration.Api;

[ApiController]
[Route("api/administration/caches")]
[Authorize(Roles = "administrator")]
public sealed class CacheAdministrationController : ControllerBase
{
    private readonly CacheAdministrationService _cacheService;
    private readonly CacheAdministrationQueries _cacheQueries;

    public CacheAdministrationController(
        CacheAdministrationService cacheService,
        CacheAdministrationQueries cacheQueries)
    {
        _cacheService = cacheService;
        _cacheQueries = cacheQueries;
    }

    [HttpGet]
    public ActionResult<List<CacheOverviewDto>> GetOverview()
    {
        return _cacheQueries.GetOverview();
    }

    [HttpDelete("{name}/entries")]
    public ActionResult Clear(string name)
    {
        _cacheService.Clear(name);
        return NoContent();
    }
}
