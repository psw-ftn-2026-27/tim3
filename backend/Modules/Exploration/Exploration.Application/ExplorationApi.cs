using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Contracts;
using Exploration.Domain.Tours;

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

    // The counts cover only tours that were run, so the answer is built from the found tours.
    public async Task<List<TourRunCounts>> SearchTourRunCountsAsync(string text, DateOnly from, DateOnly to)
    {
        var tours = await _tourReadRepository.SearchPublishedAndArchivedAsync(text);
        var counts = await _tourExecutionReadRepository.CountRunsByTourAsync(
            tours.Select(tour => tour.Id).ToList(), from, to);
        var countsByTour = counts.ToDictionary(count => count.TourId);

        return tours
            .Select(tour => ToRunCounts(tour, countsByTour.GetValueOrDefault(tour.Id)))
            .ToList();
    }

    public async Task<List<CompletedTour>> GetCompletedToursAsync(Guid userId)
    {
        var tours = await _tourExecutionReadRepository.GetCompletedToursAsync(userId);
        return tours.Select(tour => new CompletedTour(tour.Id, tour.Name, tour.Difficulty.ToString())).ToList();
    }

    public async Task<List<TourCompletion>> GetAllTourCompletionsAsync()
    {
        var completions = await _tourExecutionReadRepository.GetAllCompletionsAsync();
        return completions
            .Select(completion => new TourCompletion(completion.TouristId, completion.TourId, completion.FirstCompletedAt))
            .ToList();
    }

    public Task<List<Guid>> GetToursWithReachedKeyPointsAsync(Guid userId, DateTime from, DateTime to)
    {
        return _tourExecutionReadRepository.GetToursWithReachedKeyPointsAsync(userId, from, to);
    }

    private static TourRunCounts ToRunCounts(TourNameAndStatusDto tour, TourRunCountsDto? counts)
    {
        return new TourRunCounts(
            tour.Id,
            tour.Name,
            tour.Status == TourStatus.Archived ? TourPublicationStatus.Archived : TourPublicationStatus.Published,
            counts?.StartedTourists ?? 0,
            counts?.CompletedTourists ?? 0);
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
