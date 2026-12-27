using Games.Application.QuizParticipations;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.QuizParticipations;

internal sealed class QuizParticipationReadRepository : IQuizParticipationReadRepository
{
    private readonly GamesDbContext _dbContext;

    public QuizParticipationReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> GetExperienceSumAsync(Guid explorerId)
    {
        return _dbContext.QuizParticipations
            .Where(participation => participation.ExplorerId == explorerId)
            .SumAsync(participation => participation.ExperienceGained ?? 0);
    }

    public Task<Dictionary<DateOnly, int>> CountSolvedByDayAsync(DateOnly from, DateOnly to)
    {
        return _dbContext.QuizParticipations
            .Where(participation => participation.SolvedAt != null
                && DateOnly.FromDateTime(participation.SolvedAt!.Value) >= from
                && DateOnly.FromDateTime(participation.SolvedAt!.Value) <= to)
            .GroupBy(participation => DateOnly.FromDateTime(participation.SolvedAt!.Value))
            .Select(day => new { Date = day.Key, Count = day.Count() })
            .ToDictionaryAsync(day => day.Date, day => day.Count);
    }
}
