using Recommendations.Contracts;
using Recommendations.Core.GraphBuilding;
using Recommendations.Core.Preferences;
using Recommendations.Core.UserGraph;

namespace Recommendations.Core;

public sealed class RecommendationsApi : IRecommendationsApi
{
    // More than is shown, because the asking module drops some of them by its own rules.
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
        var preferences = await GetPreferencesAsync(userId);
        var optedOutUserIds = await _preferencesRepository.GetOptedOutUserIdsAsync();

        var linkedUsers = await _userGraph.FindLinkedUsersAsync(
            userId, preferences.DismissedUserIds, optedOutUserIds, MaxCandidates);
        if (linkedUsers is null)
        {
            return UserCandidateLookup.Unavailable();
        }

        return UserCandidateLookup.Available(linkedUsers.Select(ToCandidate).ToList());
    }

    public async Task DismissUserAsync(Guid userId, Guid dismissedUserId)
    {
        var preferences = await GetOrAddPreferencesAsync(userId);

        preferences.DismissUser(dismissedUserId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<TourCandidateLookup> GetTourCandidatesAsync(Guid userId, Guid completedTourId)
    {
        var preferences = await GetPreferencesAsync(userId);
        var optedOutUserIds = await _preferencesRepository.GetOptedOutUserIdsAsync();

        var transitions = await FindFrequentTransitionsAsync([completedTourId], optedOutUserIds);
        if (transitions is null)
        {
            return TourCandidateLookup.Unavailable();
        }
        var popularTourIds = await _userGraph.FindPopularTourIdsAsync(
            userId, preferences.DismissedTourIds, optedOutUserIds, MaxCandidates);
        if (popularTourIds is null)
        {
            return TourCandidateLookup.Unavailable();
        }

        return TourCandidateLookup.Available(
            transitions.Select(transition => new CommonNextTour(transition.ToTourId, transition.UserCount)).ToList(),
            popularTourIds,
            preferences.DismissedTourIds.ToList());
    }

    public async Task<TourPathLookup> GetTourPathsAsync(Guid tourId)
    {
        var optedOutUserIds = await _preferencesRepository.GetOptedOutUserIdsAsync();

        var firstSteps = await FindFrequentTransitionsAsync([tourId], optedOutUserIds);
        if (firstSteps is null)
        {
            return TourPathLookup.Unavailable();
        }
        var secondSteps = await FindFrequentTransitionsAsync(
            firstSteps.Select(step => step.ToTourId).ToList(), optedOutUserIds);
        if (secondSteps is null)
        {
            return TourPathLookup.Unavailable();
        }

        return TourPathLookup.Available(GetMostFrequentPaths(tourId, firstSteps, secondSteps));
    }

    public async Task DismissTourAsync(Guid userId, Guid tourId)
    {
        var preferences = await GetOrAddPreferencesAsync(userId);

        preferences.DismissTour(tourId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<UserRecommendationSettings> GetSettingsAsync(Guid userId)
    {
        var preferences = await GetPreferencesAsync(userId);

        return new UserRecommendationSettings(preferences.HasOptedOut);
    }

    public async Task OptOutAsync(Guid userId)
    {
        var preferences = await GetOrAddPreferencesAsync(userId);

        preferences.OptOut();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task OptInAsync(Guid userId)
    {
        var preferences = await _preferencesRepository.GetByUserIdAsync(userId);
        if (preferences is null)
        {
            // A user without a record has not opted out, so there is nothing to save.
            return;
        }

        preferences.OptIn();
        await _unitOfWork.SaveChangesAsync();
    }

    public void RequestRefresh()
    {
        _refreshSignal.Request();
    }

    // For reading only: a user without a record gets an empty one that is not saved.
    private async Task<RecommendationPreferences> GetPreferencesAsync(Guid userId)
    {
        return await _preferencesRepository.GetByUserIdAsync(userId) ?? new RecommendationPreferences(userId);
    }

    private async Task<RecommendationPreferences> GetOrAddPreferencesAsync(Guid userId)
    {
        var preferences = await _preferencesRepository.GetByUserIdAsync(userId);
        if (preferences is null)
        {
            preferences = new RecommendationPreferences(userId);
            _preferencesRepository.Add(preferences);
        }
        return preferences;
    }

    // The graph returns the most frequent transitions first, so the limit never drops a frequent one in
    // favour of one that is not.
    private async Task<List<TourTransition>?> FindFrequentTransitionsAsync(
        List<Guid> fromTourIds, List<Guid> optedOutUserIds)
    {
        var transitions = await _userGraph.FindTourTransitionsAsync(fromTourIds, optedOutUserIds, MaxCandidates);
        return transitions?.Where(transition => transition.IsFrequent).ToList();
    }

    // A path is as frequent as its less frequent step.
    private static List<TourPath> GetMostFrequentPaths(
        Guid tourId, List<TourTransition> firstSteps, List<TourTransition> secondSteps)
    {
        return firstSteps
            .Join(secondSteps, first => first.ToTourId, second => second.FromTourId, (first, second) => (first, second))
            .Where(path => path.second.ToTourId != tourId)
            .OrderByDescending(path => Math.Min(path.first.UserCount, path.second.UserCount))
            .Take(MaxCandidates)
            .Select(path => new TourPath(path.first.ToTourId, path.second.ToTourId))
            .ToList();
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
