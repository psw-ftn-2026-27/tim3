using Games.Application.Quizzes;
using Games.Domain.Chains;
using Games.Domain.Quizzes;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Quizzes;

internal sealed class QuizRepository : IQuizRepository
{
    private readonly GamesDbContext _dbContext;

    public QuizRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Quiz?> GetByIdAsync(Guid id)
    {
        return _dbContext.Quizzes.FirstOrDefaultAsync(quiz => quiz.Id == id);
    }

    public Task<List<Quiz>> GetByThematicChallengeAsync(Guid thematicChallengeId)
    {
        return _dbContext.Quizzes
            .Where(quiz => quiz.ChainMembership!.Kind == ChainKind.ThematicChallenge
                && quiz.ChainMembership.ChainId == thematicChallengeId)
            .ToListAsync();
    }

    public Task<List<Quiz>> GetByCompetitionAsync(Guid competitionId)
    {
        return _dbContext.Quizzes
            .Where(quiz => quiz.ChainMembership!.Kind == ChainKind.Competition
                && quiz.ChainMembership.ChainId == competitionId)
            .ToListAsync();
    }

    public void Add(Quiz quiz)
    {
        _dbContext.Quizzes.Add(quiz);
    }

    public void Remove(Quiz quiz)
    {
        _dbContext.Quizzes.Remove(quiz);
    }
}
