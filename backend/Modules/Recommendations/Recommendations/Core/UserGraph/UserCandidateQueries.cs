using Recommendations.Contracts;
using Recommendations.Core.Preferences;

namespace Recommendations.Core.UserGraph;

public sealed class UserCandidateQueries
{
    // More than is shown, because the asking module drops some of them by its own rules.
    private const int MaxCandidates = 50;

    private readonly IRecommendationPreferencesRepository _preferencesRepository;
    private readonly IUserGraph _userGraph;

    public UserCandidateQueries(
        IRecommendationPreferencesRepository preferencesRepository,
        IUserGraph userGraph)
    {
        _preferencesRepository = preferencesRepository;
        _userGraph = userGraph;
    }

    public async Task<UserCandidateLookup> GetUserCandidatesAsync(Guid userId)
    {
        var preferences = await _preferencesRepository.GetByUserIdAsync(userId)
            ?? new RecommendationPreferences(userId);
        var optedOutUserIds = await _preferencesRepository.GetOptedOutUserIdsAsync();

        var linkedUsers = await _userGraph.FindLinkedUsersAsync(
            userId, preferences.DismissedUserIds, optedOutUserIds, MaxCandidates);
        if (linkedUsers is null)
        {
            return UserCandidateLookup.Unavailable();
        }

        return UserCandidateLookup.Available(linkedUsers.Select(ToCandidate).ToList());
    }

    private static UserCandidate ToCandidate(LinkedUser linked)
    {
        return new UserCandidate(
            linked.UserId,
            linked.SharedFollows.Count > 0,
            linked.SharedFollows.VisibleCount,
            linked.SharedClubIds);
    }
}
