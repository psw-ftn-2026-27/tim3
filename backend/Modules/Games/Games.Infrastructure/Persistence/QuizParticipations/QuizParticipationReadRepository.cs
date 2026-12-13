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
}
