using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Contracts;

namespace Exploration.Application;

public sealed class ExplorationApi : IExplorationApi
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly ITourExecutionReadRepository _tourExecutionReadRepository;

    public ExplorationApi(ITourReadRepository tourReadRepository, ITourExecutionReadRepository tourExecutionReadRepository)
    {
        _tourReadRepository = tourReadRepository;
        _tourExecutionReadRepository = tourExecutionReadRepository;
    }

    public Task<Guid?> GetTourAuthorIdAsync(Guid tourId)
    {
        return _tourReadRepository.GetAuthorIdAsync(tourId);
    }

    public Task<bool> GetTourAvailabilityAsync(Guid tourId)
    {
        return _tourReadRepository.IsPublishedAsync(tourId);
    }

    public async Task<List<TourName>> GetTourNamesAsync(List<Guid> tourIds)
    {
        var names = await _tourReadRepository.GetNamesAsync(tourIds);
        return names.Select(name => new TourName(name.Id, name.Name)).ToList();
    }

    public async Task<TourNameSearchResult> SearchPublishedToursAsync(string text, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var names = await _tourReadRepository.SearchPublishedNamesAsync(text, page, pageSize);
        var items = names.Items.Select(name => new TourName(name.Id, name.Name)).ToList();
        return new TourNameSearchResult(items, names.TotalCount);
    }

    public Task<List<Guid>> GetTourCompletersAsync(Guid tourId, List<Guid> userIds)
    {
        return _tourExecutionReadRepository.GetCompleterIdsAsync(tourId, userIds);
    }

    public async Task<List<TourStartLocation>> GetTourStartLocationsAsync(List<Guid> tourIds)
    {
        var locations = await _tourReadRepository.GetPublicStartLocationsAsync(tourIds);
        return locations
            .Select(location => new TourStartLocation(location.Id, location.Latitude, location.Longitude))
            .ToList();
    }

    public async Task<List<DailyTourActivity>> GetDailyTourActivityAsync(DateOnly from, DateOnly to)
    {
        var started = await _tourExecutionReadRepository.CountStartedByDayAsync(from, to);
        var completed = await _tourExecutionReadRepository.CountCompletedByDayAsync(from, to);

        return started.Keys.Union(completed.Keys)
            .Order()
            .Select(date => new DailyTourActivity(date, started.GetValueOrDefault(date), completed.GetValueOrDefault(date)))
            .ToList();
    }

    // One read covers all the pairs. It also finds a given user on a tour given only for someone
    // else, so the answer is built from the given pairs and not from what was read.
    public async Task<List<TourRunTimes>> GetTourRunTimesAsync(List<UserTour> userTours)
    {
        var runTimes = await _tourExecutionReadRepository.GetRunTimesAsync(
            userTours.Select(userTour => userTour.UserId).Distinct().ToList(),
            userTours.Select(userTour => userTour.TourId).Distinct().ToList());
        var timesByUserTour = runTimes.ToDictionary(times => new UserTour(times.TouristId, times.TourId));

        return userTours
            .Distinct()
            .Select(userTour => ToRunTimes(userTour, timesByUserTour.GetValueOrDefault(userTour)))
            .ToList();
    }

    public async Task<List<CompletedTour>> GetCompletedToursAsync(Guid userId)
    {
        var tours = await _tourExecutionReadRepository.GetCompletedToursAsync(userId);
        return tours.Select(tour => new CompletedTour(tour.Id, tour.Name, tour.Difficulty.ToString())).ToList();
    }

    private static TourRunTimes ToRunTimes(UserTour userTour, TourRunTimesDto? times)
    {
        return new TourRunTimes(
            userTour.UserId,
            userTour.TourId,
            times?.FirstStartedAt,
            times?.CompletedRunStartedAt,
            times?.CompletedRunEndedAt);
    }
}
