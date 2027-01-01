using Games.Domain.QuizParticipations;

namespace Games.Application.QuizParticipations;

public interface IQuizParticipationRepository
{
    Task<QuizParticipation?> GetAsync(Guid quizId, Guid explorerId, Guid? lobbyId);
    Task<List<QuizParticipation>> GetByExplorerAsync(Guid explorerId);
    void Add(QuizParticipation participation);
}
