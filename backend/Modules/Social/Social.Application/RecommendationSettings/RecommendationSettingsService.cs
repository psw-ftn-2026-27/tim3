using Recommendations.Contracts;

namespace Social.Application.RecommendationSettings;

// The user's choice belongs to Recommendations, which saves it in its own transaction.
public sealed class RecommendationSettingsService
{
    private readonly IRecommendationsApi _recommendationsApi;

    public RecommendationSettingsService(IRecommendationsApi recommendationsApi)
    {
        _recommendationsApi = recommendationsApi;
    }

    public async Task OptOutAsync(Guid userId)
    {
        await _recommendationsApi.OptOutAsync(userId);
    }

    public async Task OptInAsync(Guid userId)
    {
        await _recommendationsApi.OptInAsync(userId);
    }
}
