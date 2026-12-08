using Exploration.Application.Tours;
using Exploration.Contracts;

namespace Exploration.Application;

public sealed class ExplorationApi : IExplorationApi
{
    private readonly ITourReadRepository _tourReadRepository;

    public ExplorationApi(ITourReadRepository tourReadRepository)
    {
        _tourReadRepository = tourReadRepository;
    }

    public Task<Guid?> GetTourAuthorIdAsync(Guid tourId)
    {
        return _tourReadRepository.GetAuthorIdAsync(tourId);
    }

    public Task<bool> GetTourAvailabilityAsync(Guid tourId)
    {
        return _tourReadRepository.IsPublishedAsync(tourId);
    }

    public async Task<List<TourName>> GetTourNamesAsync(List<Guid> tourIds)
    {
        var names = await _tourReadRepository.GetNamesAsync(tourIds);
        return names.Select(name => new TourName(name.Id, name.Name)).ToList();
    }

    public async Task<TourNameSearchResult> SearchPublishedToursAsync(string text, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var names = await _tourReadRepository.SearchPublishedNamesAsync(text, page, pageSize);
        var items = names.Items.Select(name => new TourName(name.Id, name.Name)).ToList();
        return new TourNameSearchResult(items, names.TotalCount);
    }
}
