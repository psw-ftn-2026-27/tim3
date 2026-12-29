using Recommendations.Contracts;

namespace Social.Application.RecommendationSettings;

public sealed class RecommendationSettingsQueries
{
    private readonly IRecommendationsApi _recommendationsApi;

    public RecommendationSettingsQueries(IRecommendationsApi recommendationsApi)
    {
        _recommendationsApi = recommendationsApi;
    }

    public async Task<RecommendationSettingsDto> GetMySettingsAsync(Guid userId)
    {
        var settings = await _recommendationsApi.GetSettingsAsync(userId);
        return new RecommendationSettingsDto(settings.HasOptedOut);
    }
}
