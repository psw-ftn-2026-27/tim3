using Recommendations.Contracts;

namespace Exploration.Application.TourSuggesting;

// Dismissed tours belong to Recommendations, which saves them in its own transaction.
public sealed class TourSuggestingService
{
    private readonly IRecommendationsApi _recommendationsApi;

    public TourSuggestingService(IRecommendationsApi recommendationsApi)
    {
        _recommendationsApi = recommendationsApi;
    }

    public async Task DismissAsync(Guid touristId, Guid tourId)
    {
        await _recommendationsApi.DismissTourAsync(touristId, tourId);
    }
}
