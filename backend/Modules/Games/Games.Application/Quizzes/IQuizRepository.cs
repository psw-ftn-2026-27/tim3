using Games.Domain.Quizzes;

namespace Games.Application.Quizzes;

public interface IQuizRepository
{
    Task<Quiz?> GetByIdAsync(Guid id);
    Task<List<Quiz>> GetByThematicChallengeAsync(Guid thematicChallengeId);
    Task<List<Quiz>> GetByCompetitionAsync(Guid competitionId);
    void Add(Quiz quiz);
    void Remove(Quiz quiz);
}
