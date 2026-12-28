namespace Recommendations.Core.Preferences;

public interface IRecommendationPreferencesRepository
{
    Task<RecommendationPreferences?> GetByUserIdAsync(Guid userId);
    void Add(RecommendationPreferences preferences);
}
