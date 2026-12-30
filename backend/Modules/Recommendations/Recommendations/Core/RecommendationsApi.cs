using Recommendations.Contracts;
using Recommendations.Core.GraphBuilding;
using Recommendations.Core.Preferences;
using Recommendations.Core.UserGraph;

namespace Recommendations.Core;

// The contract as other modules see it. Each question goes to the class that answers it.
public sealed class RecommendationsApi : IRecommendationsApi
{
    private readonly UserCandidateQueries _userCandidateQueries;
    private readonly UserConnectionQueries _userConnectionQueries;
    private readonly TourCandidateQueries _tourCandidateQueries;
    private readonly PreferencesService _preferencesService;
    private readonly GraphRefreshSignal _refreshSignal;

    public RecommendationsApi(
        UserCandidateQueries userCandidateQueries,
        UserConnectionQueries userConnectionQueries,
        TourCandidateQueries tourCandidateQueries,
        PreferencesService preferencesService,
        GraphRefreshSignal refreshSignal)
    {
        _userCandidateQueries = userCandidateQueries;
        _userConnectionQueries = userConnectionQueries;
        _tourCandidateQueries = tourCandidateQueries;
        _preferencesService = preferencesService;
        _refreshSignal = refreshSignal;
    }

    public Task<UserCandidateLookup> GetUserCandidatesAsync(Guid userId)
    {
        return _userCandidateQueries.GetUserCandidatesAsync(userId);
    }

    public Task<UserConnectionLookup> GetUserConnectionAsync(Guid userId, Guid otherUserId)
    {
        return _userConnectionQueries.GetUserConnectionAsync(userId, otherUserId);
    }

    public Task DismissUserAsync(Guid userId, Guid dismissedUserId)
    {
        return _preferencesService.DismissUserAsync(userId, dismissedUserId);
    }

    public Task<TourCandidateLookup> GetTourCandidatesAsync(Guid userId, Guid completedTourId)
    {
        return _tourCandidateQueries.GetTourCandidatesAsync(userId, completedTourId);
    }

    public Task<TourPathLookup> GetTourPathsAsync(Guid tourId)
    {
        return _tourCandidateQueries.GetTourPathsAsync(tourId);
    }

    public Task DismissTourAsync(Guid userId, Guid tourId)
    {
        return _preferencesService.DismissTourAsync(userId, tourId);
    }

    public Task<UserRecommendationSettings> GetSettingsAsync(Guid userId)
    {
        return _preferencesService.GetSettingsAsync(userId);
    }

    public Task OptOutAsync(Guid userId)
    {
        return _preferencesService.OptOutAsync(userId);
    }

    public Task OptInAsync(Guid userId)
    {
        return _preferencesService.OptInAsync(userId);
    }

    public void RequestRefresh()
    {
        _refreshSignal.Request();
    }
}
