using Recommendations.Contracts;
using Recommendations.Core.GraphBuilding;
using Recommendations.Core.Preferences;
using Recommendations.Core.UserGraph;

namespace Recommendations.Core;

public sealed class RecommendationsApi : IRecommendationsApi
{
    // More than the five shown, because the asking module drops some of them by its own rules.
    private const int MaxCandidates = 50;

    private readonly IRecommendationPreferencesRepository _preferencesRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserGraph _userGraph;
    private readonly GraphRefreshSignal _refreshSignal;

    public RecommendationsApi(
        IRecommendationPreferencesRepository preferencesRepository,
        IUnitOfWork unitOfWork,
        IUserGraph userGraph,
        GraphRefreshSignal refreshSignal)
    {
        _preferencesRepository = preferencesRepository;
        _unitOfWork = unitOfWork;
        _userGraph = userGraph;
        _refreshSignal = refreshSignal;
    }

    public async Task<UserCandidateLookup> GetUserCandidatesAsync(Guid userId)
    {
        var preferences = await _preferencesRepository.GetByUserIdAsync(userId)
            ?? new RecommendationPreferences(userId);

        var linkedUsers = await _userGraph.FindLinkedUsersAsync(userId, preferences.DismissedUserIds, MaxCandidates);
        if (linkedUsers is null)
        {
            return UserCandidateLookup.Unavailable();
        }

        return UserCandidateLookup.Available(linkedUsers
            .Select(linked => new UserCandidate(
                linked.UserId,
                linked.SharedFollows.Count > 0,
                linked.SharedFollows.VisibleCount,
                linked.SharedClubIds))
            .ToList());
    }

    public async Task DismissUserAsync(Guid userId, Guid dismissedUserId)
    {
        var preferences = await _preferencesRepository.GetByUserIdAsync(userId);
        if (preferences is null)
        {
            preferences = new RecommendationPreferences(userId);
            _preferencesRepository.Add(preferences);
        }

        preferences.DismissUser(dismissedUserId);
        await _unitOfWork.SaveChangesAsync();
    }

    public void RequestRefresh()
    {
        _refreshSignal.Request();
    }
}
