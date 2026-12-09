using Exploration.Contracts;
using Shared.Domain;

namespace Social.Application.TourLinking;

public sealed class TourLinkingQueries
{
    private readonly IExplorationApi _explorationApi;

    public TourLinkingQueries(IExplorationApi explorationApi)
    {
        _explorationApi = explorationApi;
    }

    // Published tours an author may link a blog to, searched by name. The contract's result is
    // repackaged into Social's own DTO so the module never exposes an Exploration type.
    public async Task<PageResult<AvailableTourDto>> SearchAvailableToursAsync(string text, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var result = await _explorationApi.SearchPublishedToursAsync(text ?? "", page, pageSize);
        var items = result.Items
            .Select(tour => new AvailableTourDto(tour.TourId, tour.Name))
            .ToList();

        return new PageResult<AvailableTourDto>(items, result.TotalCount);
    }
}
