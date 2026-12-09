namespace Games.Application.QuizParticipations;

public interface IQuizParticipationReadRepository
{
    Task<int> GetExperienceSumAsync(Guid explorerId);
}
