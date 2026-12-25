using Games.Application.LocationChallengeParticipations;
using Games.Application.QuizParticipations;
using Games.Application.SocialChallengeExecutions;
using Games.Contracts;

namespace Games.Application;

public sealed class GamesApi : IGamesApi
{
    private readonly IQuizParticipationReadRepository _quizParticipationReadRepository;
    private readonly ILocationChallengeParticipationReadRepository _locationChallengeParticipationReadRepository;
    private readonly ISocialChallengeExecutionReadRepository _socialChallengeExecutionReadRepository;

    public GamesApi(
        IQuizParticipationReadRepository quizParticipationReadRepository,
        ILocationChallengeParticipationReadRepository locationChallengeParticipationReadRepository,
        ISocialChallengeExecutionReadRepository socialChallengeExecutionReadRepository)
    {
        _quizParticipationReadRepository = quizParticipationReadRepository;
        _locationChallengeParticipationReadRepository = locationChallengeParticipationReadRepository;
        _socialChallengeExecutionReadRepository = socialChallengeExecutionReadRepository;
    }

    public async Task<List<DailySolvedChallenges>> GetDailySolvedChallengesAsync(DateOnly from, DateOnly to)
    {
        var quizzes = await _quizParticipationReadRepository.CountSolvedByDayAsync(from, to);
        var locationChallenges = await _locationChallengeParticipationReadRepository.CountSolvedByDayAsync(from, to);
        var socialChallenges = await _socialChallengeExecutionReadRepository.CountSolvedByDayAsync(from, to);

        return quizzes.Concat(locationChallenges).Concat(socialChallenges)
            .GroupBy(day => day.Key, day => day.Value)
            .OrderBy(day => day.Key)
            .Select(day => new DailySolvedChallenges(day.Key, day.Sum()))
            .ToList();
    }
}
