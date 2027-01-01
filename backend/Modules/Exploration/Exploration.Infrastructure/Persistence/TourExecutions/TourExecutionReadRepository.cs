using Exploration.Application.AudioGuides;
using Exploration.Application.TourExecuting;
using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.TourExecutions;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourExecutions;

internal sealed class TourExecutionReadRepository : ITourExecutionReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourExecutionReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // The next key point is the first one by order that the execution has not reached. Its projection
    // selects only its name and location, so its secret never leaves the database. The same holds for
    // the recordings of a published audio guide: a reached key point gets its recording, the next one
    // only learns that it has one. An unpublished guide gives nothing.
    public Task<ActiveTourDto?> GetActiveAsync(Guid touristId)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.TouristId == touristId && execution.Status == TourExecutionStatus.Active)
            .Join(_dbContext.Tours, execution => execution.TourId, tour => tour.Id,
                (execution, tour) => new ActiveTourDto(
                    execution.Id,
                    tour.Id,
                    tour.Name,
                    tour.KeyPoints
                        .Where(keyPoint => execution.Completions.Any(completion => completion.KeyPointId == keyPoint.Id))
                        .OrderBy(keyPoint => keyPoint.Order)
                        .Select(keyPoint => new ReachedKeyPointDto(
                            keyPoint.Name,
                            keyPoint.Secret,
                            execution.Completions.First(completion => completion.KeyPointId == keyPoint.Id).ReachedAt,
                            _dbContext.AudioGuides
                                .Where(audioGuide => audioGuide.TourId == tour.Id && audioGuide.IsPublished)
                                .SelectMany(audioGuide => audioGuide.Recordings)
                                .Where(recording => recording.KeyPointId == keyPoint.Id)
                                .Select(recording => new AudioRecordingDto(recording.AudioAddress, recording.Transcript))
                                .FirstOrDefault()))
                        .ToList(),
                    tour.KeyPoints
                        .Where(keyPoint => !execution.Completions.Any(completion => completion.KeyPointId == keyPoint.Id))
                        .OrderBy(keyPoint => keyPoint.Order)
                        .Select(keyPoint => new NextKeyPointDto(
                            keyPoint.Name,
                            new GeoLocationDto(keyPoint.Location.Latitude, keyPoint.Location.Longitude),
                            false,
                            _dbContext.AudioGuides.Any(audioGuide => audioGuide.TourId == tour.Id
                                && audioGuide.IsPublished
                                && audioGuide.Recordings.Any(recording => recording.KeyPointId == keyPoint.Id))))
                        .FirstOrDefault()))
            .FirstOrDefaultAsync();
    }

    // Another tourist's execution is reported as missing, so its existence is not revealed. Reached key
    // points carry their recordings when the tour's audio guide is published, so the page can still play
    // the last key point's recording after the tour has ended.
    public Task<TourExecutionDto?> GetByIdAsync(Guid touristId, Guid executionId)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.Id == executionId && execution.TouristId == touristId)
            .Join(_dbContext.Tours, execution => execution.TourId, tour => tour.Id,
                (execution, tour) => new TourExecutionDto(
                    tour.Name,
                    execution.Status,
                    execution.EndedAt,
                    tour.KeyPoints
                        .Where(keyPoint => execution.Completions.Any(completion => completion.KeyPointId == keyPoint.Id))
                        .OrderBy(keyPoint => keyPoint.Order)
                        .Select(keyPoint => new ReachedKeyPointDto(
                            keyPoint.Name,
                            keyPoint.Secret,
                            execution.Completions.First(completion => completion.KeyPointId == keyPoint.Id).ReachedAt,
                            _dbContext.AudioGuides
                                .Where(audioGuide => audioGuide.TourId == tour.Id && audioGuide.IsPublished)
                                .SelectMany(audioGuide => audioGuide.Recordings)
                                .Where(recording => recording.KeyPointId == keyPoint.Id)
                                .Select(recording => new AudioRecordingDto(recording.AudioAddress, recording.Transcript))
                                .FirstOrDefault()))
                        .ToList()))
            .FirstOrDefaultAsync();
    }

    public Task<List<Guid>> GetCompleterIdsAsync(Guid tourId, List<Guid> userIds)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.TourId == tourId
                && execution.Status == TourExecutionStatus.Completed
                && userIds.Contains(execution.TouristId))
            .Select(execution => execution.TouristId)
            .Distinct()
            .ToListAsync();
    }

    public Task<Dictionary<DateOnly, int>> CountStartedByDayAsync(DateOnly from, DateOnly to)
    {
        return _dbContext.TourExecutions
            .Where(execution => DateOnly.FromDateTime(execution.StartedAt) >= from
                && DateOnly.FromDateTime(execution.StartedAt) <= to)
            .GroupBy(execution => DateOnly.FromDateTime(execution.StartedAt))
            .Select(day => new { Date = day.Key, Count = day.Count() })
            .ToDictionaryAsync(day => day.Date, day => day.Count);
    }

    public Task<Dictionary<DateOnly, int>> CountCompletedByDayAsync(DateOnly from, DateOnly to)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.Status == TourExecutionStatus.Completed
                && DateOnly.FromDateTime(execution.EndedAt!.Value) >= from
                && DateOnly.FromDateTime(execution.EndedAt!.Value) <= to)
            .GroupBy(execution => DateOnly.FromDateTime(execution.EndedAt!.Value))
            .Select(day => new { Date = day.Key, Count = day.Count() })
            .ToDictionaryAsync(day => day.Date, day => day.Count);
    }

    public Task<List<TourRunTimesDto>> GetRunTimesAsync(List<Guid> touristIds, List<Guid> tourIds)
    {
        return _dbContext.TourExecutions
            .Where(execution => touristIds.Contains(execution.TouristId) && tourIds.Contains(execution.TourId))
            .GroupBy(execution => new { execution.TouristId, execution.TourId })
            .Select(runs => new TourRunTimesDto(
                runs.Key.TouristId,
                runs.Key.TourId,
                runs.Min(run => run.StartedAt),
                runs.Where(run => run.Status == TourExecutionStatus.Completed)
                    .OrderBy(run => run.EndedAt)
                    .Select(run => (DateTime?)run.StartedAt)
                    .FirstOrDefault(),
                runs.Where(run => run.Status == TourExecutionStatus.Completed)
                    .Min(run => run.EndedAt)))
            .ToListAsync();
    }

    public Task<List<TourRunCountsDto>> CountRunsByTourAsync(List<Guid> tourIds, DateOnly from, DateOnly to)
    {
        return _dbContext.TourExecutions
            .Where(execution => tourIds.Contains(execution.TourId)
                && DateOnly.FromDateTime(execution.StartedAt) >= from
                && DateOnly.FromDateTime(execution.StartedAt) <= to)
            .GroupBy(execution => execution.TourId)
            .Select(runs => new TourRunCountsDto(
                runs.Key,
                runs.Select(run => run.TouristId).Distinct().Count(),
                runs.Where(run => run.Status == TourExecutionStatus.Completed)
                    .Select(run => run.TouristId)
                    .Distinct()
                    .Count()))
            .ToListAsync();
    }

    // Reading the tours, not the runs, lists a tour completed more than once only once.
    public Task<List<CompletedTourDto>> GetCompletedToursAsync(Guid touristId)
    {
        return _dbContext.Tours
            .Where(tour => _dbContext.TourExecutions.Any(execution => execution.TourId == tour.Id
                && execution.TouristId == touristId
                && execution.Status == TourExecutionStatus.Completed))
            .OrderBy(tour => tour.Name)
            .Select(tour => new CompletedTourDto(tour.Id, tour.Name, tour.Difficulty))
            .ToListAsync();
    }

    public Task<List<TourCompletionDto>> GetAllCompletionsAsync()
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.Status == TourExecutionStatus.Completed)
            .GroupBy(execution => new { execution.TouristId, execution.TourId })
            .Select(runs => new TourCompletionDto(
                runs.Key.TouristId,
                runs.Key.TourId,
                runs.Min(run => run.EndedAt!.Value)))
            .ToListAsync();
    }

    public Task<List<Guid>> GetToursWithReachedKeyPointsAsync(Guid touristId, DateTime from, DateTime to)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.TouristId == touristId
                && execution.Completions.Any(completion => completion.ReachedAt >= from && completion.ReachedAt < to))
            .Select(execution => execution.TourId)
            .Distinct()
            .ToListAsync();
    }

    public Task<Guid?> GetCompletedTourIdAsync(Guid touristId, Guid executionId)
    {
        return _dbContext.TourExecutions
            .Where(execution => execution.Id == executionId
                && execution.TouristId == touristId
                && execution.Status == TourExecutionStatus.Completed)
            .Select(execution => (Guid?)execution.TourId)
            .SingleOrDefaultAsync();
    }
}
