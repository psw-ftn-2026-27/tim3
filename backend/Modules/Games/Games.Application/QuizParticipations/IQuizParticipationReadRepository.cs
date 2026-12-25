namespace Games.Application.QuizParticipations;

public interface IQuizParticipationReadRepository
{
    Task<int> GetExperienceSumAsync(Guid explorerId);
    Task<Dictionary<DateOnly, int>> CountSolvedByDayAsync(DateOnly from, DateOnly to);
}
