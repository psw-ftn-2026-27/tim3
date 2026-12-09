using Games.Application.LocationChallengeParticipations;
using Games.Application.QuizParticipations;
using Games.Application.SocialChallengeExecutions;

namespace Games.Application.ExplorerExperiences;

// P6: the XP an explorer gained before the total was kept, summed from the participations in one place,
// so that the total shown before the first reward and the total the first reward starts from are the same.
public sealed class EarlierExperienceSum
{
    private readonly IQuizParticipationReadRepository _quizParticipationReadRepository;
    private readonly ILocationChallengeParticipationReadRepository _locationChallengeParticipationReadRepository;
    private readonly ISocialChallengeExecutionReadRepository _socialChallengeExecutionReadRepository;

    public EarlierExperienceSum(
        IQuizParticipationReadRepository quizParticipationReadRepository,
        ILocationChallengeParticipationReadRepository locationChallengeParticipationReadRepository,
        ISocialChallengeExecutionReadRepository socialChallengeExecutionReadRepository)
    {
        _quizParticipationReadRepository = quizParticipationReadRepository;
        _locationChallengeParticipationReadRepository = locationChallengeParticipationReadRepository;
        _socialChallengeExecutionReadRepository = socialChallengeExecutionReadRepository;
    }

    public async Task<int> CalculateAsync(Guid explorerId)
    {
        var quizExperience = await _quizParticipationReadRepository.GetExperienceSumAsync(explorerId);
        var locationChallengeExperience = await _locationChallengeParticipationReadRepository.GetExperienceSumAsync(explorerId);
        var socialChallengeExperience = await _socialChallengeExecutionReadRepository.GetExperienceSumAsync(explorerId);

        return quizExperience + locationChallengeExperience + socialChallengeExperience;
    }
}
