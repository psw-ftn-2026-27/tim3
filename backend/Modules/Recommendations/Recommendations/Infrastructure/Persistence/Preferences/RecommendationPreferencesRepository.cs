using Microsoft.EntityFrameworkCore;
using Recommendations.Core.Preferences;

namespace Recommendations.Infrastructure.Persistence.Preferences;

internal sealed class RecommendationPreferencesRepository : IRecommendationPreferencesRepository
{
    private readonly RecommendationsDbContext _dbContext;

    public RecommendationPreferencesRepository(RecommendationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<RecommendationPreferences?> GetByUserIdAsync(Guid userId)
    {
        return _dbContext.RecommendationPreferences.SingleOrDefaultAsync(preferences => preferences.UserId == userId);
    }

    public Task<List<Guid>> GetOptedOutUserIdsAsync()
    {
        return _dbContext.RecommendationPreferences
            .Where(preferences => preferences.HasOptedOut)
            .Select(preferences => preferences.UserId)
            .ToListAsync();
    }

    public void Add(RecommendationPreferences preferences)
    {
        _dbContext.RecommendationPreferences.Add(preferences);
    }
}
