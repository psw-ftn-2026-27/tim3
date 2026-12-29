using Recommendations.Contracts;
using Recommendations.Core.Preferences;

namespace Recommendations.Core.UserGraph;

public sealed class UserConnectionQueries
{
    private readonly IRecommendationPreferencesRepository _preferencesRepository;
    private readonly IUserGraph _userGraph;

    public UserConnectionQueries(
        IRecommendationPreferencesRepository preferencesRepository,
        IUserGraph userGraph)
    {
        _preferencesRepository = preferencesRepository;
        _userGraph = userGraph;
    }

    public async Task<UserConnectionLookup> GetUserConnectionAsync(Guid userId, Guid otherUserId)
    {
        var optedOutUserIds = await _preferencesRepository.GetOptedOutUserIdsAsync();

        var connection = await _userGraph.FindConnectionAsync(userId, otherUserId, optedOutUserIds);
        if (connection is null)
        {
            return UserConnectionLookup.Unavailable();
        }
        if (!connection.Exists)
        {
            return UserConnectionLookup.None();
        }

        return connection.SharedFollows.Count > 0
            ? UserConnectionLookup.SharedFollows(connection.SharedFollows.VisibleCount)
            : UserConnectionLookup.Distant();
    }
}
