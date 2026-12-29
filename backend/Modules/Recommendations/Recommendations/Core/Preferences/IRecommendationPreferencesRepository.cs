namespace Recommendations.Core.Preferences;

public interface IRecommendationPreferencesRepository
{
    Task<RecommendationPreferences?> GetByUserIdAsync(Guid userId);
    Task<List<Guid>> GetOptedOutUserIdsAsync();
    void Add(RecommendationPreferences preferences);
}
