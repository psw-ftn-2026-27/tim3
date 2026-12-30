using Games.Application.CompetitionAuthoring;
using Games.Application.ConquestChallengeAuthoring;
using Games.Application.QuizAuthoring;
using Games.Application.QuizPlaying;
using Games.Application.ThematicChallengeAuthoring;
using Shared.Domain;

namespace Games.Application.Quizzes;

public interface IQuizReadRepository
{
    Task<QuizDto?> GetByIdAsync(Guid id);
    Task<PageResult<QuizDto>> GetAllAsync(int page, int pageSize);
    Task<PageResult<PublishedQuizDto>> GetPublishedAsync(Guid explorerId, int page, int pageSize);
    Task<List<ChainChallengeDto>> GetByThematicChallengeAsync(Guid thematicChallengeId);
    Task<List<CompetitionChallengeDto>> GetByCompetitionAsync(Guid competitionId);
    Task<LocatedQuizDto?> GetLocatedAsync(Guid id);
    Task<List<LocatedQuizDto>> GetForConquestAsync();
}
