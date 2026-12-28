using Recommendations.Contracts;

namespace Social.Application.FollowSuggesting;

// Dismissed people belong to Recommendations, which saves them in its own transaction.
public sealed class FollowSuggestingService
{
    private readonly IRecommendationsApi _recommendationsApi;

    public FollowSuggestingService(IRecommendationsApi recommendationsApi)
    {
        _recommendationsApi = recommendationsApi;
    }

    public async Task DismissAsync(Guid userId, Guid dismissedUserId)
    {
        await _recommendationsApi.DismissUserAsync(userId, dismissedUserId);
    }
}
