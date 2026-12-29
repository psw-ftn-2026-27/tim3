using Exploration.Application.Tours;
using Recommendations.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourSuggesting;

// Dismissed tours belong to Recommendations, which saves them in its own transaction.
public sealed class TourSuggestingService
{
    private readonly ITourRepository _tourRepository;
    private readonly IRecommendationsApi _recommendationsApi;

    public TourSuggestingService(ITourRepository tourRepository, IRecommendationsApi recommendationsApi)
    {
        _tourRepository = tourRepository;
        _recommendationsApi = recommendationsApi;
    }

    // Recommendations knows tours only by ID, so whether the tour exists is checked here.
    public async Task DismissAsync(Guid touristId, Guid tourId)
    {
        if (await _tourRepository.GetByIdAsync(tourId) is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        await _recommendationsApi.DismissTourAsync(touristId, tourId);
    }
}
