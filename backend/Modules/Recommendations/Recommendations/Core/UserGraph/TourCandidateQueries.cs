using Recommendations.Contracts;
using Recommendations.Core.Preferences;

namespace Recommendations.Core.UserGraph;

public sealed class TourCandidateQueries
{
    // More than is shown, because the asking module drops some of them by its own rules.
    private const int MaxCandidates = 50;

    private readonly IRecommendationPreferencesRepository _preferencesRepository;
    private readonly IUserGraph _userGraph;

    public TourCandidateQueries(
        IRecommendationPreferencesRepository preferencesRepository,
        IUserGraph userGraph)
    {
        _preferencesRepository = preferencesRepository;
        _userGraph = userGraph;
    }

    public async Task<TourCandidateLookup> GetTourCandidatesAsync(Guid userId, Guid completedTourId)
    {
        var preferences = await _preferencesRepository.GetByUserIdAsync(userId)
            ?? new RecommendationPreferences(userId);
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
}
