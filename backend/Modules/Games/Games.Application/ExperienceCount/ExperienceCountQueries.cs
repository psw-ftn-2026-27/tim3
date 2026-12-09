using Games.Application.ExplorerExperiences;
using Games.Application.LocationChallengeParticipations;
using Games.Application.QuizParticipations;
using Games.Application.SocialChallengeExecutions;

namespace Games.Application.ExperienceCount;

public sealed class ExperienceCountQueries
{
    private readonly IExplorerExperienceReadRepository _explorerExperienceReadRepository;
    private readonly IQuizParticipationReadRepository _quizParticipationReadRepository;
    private readonly ILocationChallengeParticipationReadRepository _locationChallengeParticipationReadRepository;
    private readonly ISocialChallengeExecutionReadRepository _socialChallengeExecutionReadRepository;

    public ExperienceCountQueries(
        IExplorerExperienceReadRepository explorerExperienceReadRepository,
        IQuizParticipationReadRepository quizParticipationReadRepository,
        ILocationChallengeParticipationReadRepository locationChallengeParticipationReadRepository,
        ISocialChallengeExecutionReadRepository socialChallengeExecutionReadRepository)
    {
        _explorerExperienceReadRepository = explorerExperienceReadRepository;
        _quizParticipationReadRepository = quizParticipationReadRepository;
        _locationChallengeParticipationReadRepository = locationChallengeParticipationReadRepository;
        _socialChallengeExecutionReadRepository = socialChallengeExecutionReadRepository;
    }

    // Before the first reward the total is not kept yet, so it is the sum of the participations (P6), or 0 (P2).
    public async Task<TotalExperienceDto> GetTotalAsync(Guid explorerId)
    {
        var savedTotal = await _explorerExperienceReadRepository.GetTotalAsync(explorerId);
        if (savedTotal is not null)
        {
            return new TotalExperienceDto(savedTotal.Value);
        }

        var quizExperience = await _quizParticipationReadRepository.GetExperienceSumAsync(explorerId);
        var locationChallengeExperience = await _locationChallengeParticipationReadRepository.GetExperienceSumAsync(explorerId);
        var socialChallengeExperience = await _socialChallengeExecutionReadRepository.GetExperienceSumAsync(explorerId);

        return new TotalExperienceDto(quizExperience + locationChallengeExperience + socialChallengeExperience);
    }
}
