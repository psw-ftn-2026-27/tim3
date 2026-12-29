using Exploration.Application.TourAuthoring;
using Exploration.Application.TourBrowsing;
using Exploration.Application.TourSuggesting;
using Shared.Domain;

namespace Exploration.Application.Tours;

public interface ITourReadRepository
{
    Task<TourDto?> GetByIdAsync(Guid tourId);
    Task<List<PreviewKeyPointDto>> GetPurchasedKeyPointsAsync(Guid tourId);
    Task<List<TourDto>> GetByAuthorAsync(Guid authorId);
    Task<PageResult<TourDto>> GetPublishedAsync(int page, int pageSize);
    Task<PageResult<TourDto>> GetByIdsAsync(List<Guid> tourIds, int page, int pageSize);
    Task<bool> IsPublishedAsync(Guid tourId);
    Task<Guid?> GetAuthorIdAsync(Guid tourId);
    Task<List<TourNameDto>> GetNamesAsync(List<Guid> tourIds);
    Task<PageResult<TourNameDto>> SearchPublishedNamesAsync(string text, int page, int pageSize);
    Task<List<TourNameAndStatusDto>> SearchPublishedAndArchivedAsync(string text);
    Task<List<TourStartLocationDto>> GetPublicStartLocationsAsync(List<Guid> tourIds);
    Task<TourKeyPointsDto?> GetKeyPointsAsync(Guid tourId, Guid authorId);
    Task<TourPreviewDto?> GetPreviewAsync(Guid tourId, Guid userId);

    // Published tours by the author of the given tour, newest first. The given tour may be among them.
    Task<List<Guid>> GetNewestPublishedIdsBySameAuthorAsync(Guid tourId);

    // Those of the given tours that are published. The others are omitted.
    Task<List<PublishedCandidateDto>> GetPublishedCandidatesAsync(List<Guid> tourIds);
}
