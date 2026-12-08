using Games.Application.LocationChallengeParticipations;
using Games.Application.QuizParticipations;
using Games.Application.SocialChallengeExecutions;

namespace Games.Application.ExperienceCount;

public sealed class ExperienceCountQueries
{
    private readonly IQuizParticipationReadRepository _quizParticipationReadRepository;
    private readonly ILocationChallengeParticipationReadRepository _locationChallengeParticipationReadRepository;
    private readonly ISocialChallengeExecutionReadRepository _socialChallengeExecutionReadRepository;

    public ExperienceCountQueries(
        IQuizParticipationReadRepository quizParticipationReadRepository,
        ILocationChallengeParticipationReadRepository locationChallengeParticipationReadRepository,
        ISocialChallengeExecutionReadRepository socialChallengeExecutionReadRepository)
    {
        _quizParticipationReadRepository = quizParticipationReadRepository;
        _locationChallengeParticipationReadRepository = locationChallengeParticipationReadRepository;
        _socialChallengeExecutionReadRepository = socialChallengeExecutionReadRepository;
    }

    public async Task<TotalExperienceDto> GetTotalAsync(Guid explorerId)
    {
        var quizExperience = await _quizParticipationReadRepository.GetExperienceSumAsync(explorerId);
        var locationChallengeExperience = await _locationChallengeParticipationReadRepository.GetExperienceSumAsync(explorerId);
        var socialChallengeExperience = await _socialChallengeExecutionReadRepository.GetExperienceSumAsync(explorerId);

        return new TotalExperienceDto(quizExperience + locationChallengeExperience + socialChallengeExperience);
    }
}
