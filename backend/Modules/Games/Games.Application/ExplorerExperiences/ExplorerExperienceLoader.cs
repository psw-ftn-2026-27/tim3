using Games.Application.LocationChallengeParticipations;
using Games.Application.QuizParticipations;
using Games.Application.SocialChallengeExecutions;
using Games.Domain.ExplorerExperiences;

namespace Games.Application.ExplorerExperiences;

// The quiz, location challenge and social challenge services all award XP, and an explorer may gain XP
// before the total is ever kept, so they share this class to load the total or start it.
public sealed class ExplorerExperienceLoader
{
    private readonly IExplorerExperienceRepository _explorerExperienceRepository;
    private readonly IQuizParticipationReadRepository _quizParticipationReadRepository;
    private readonly ILocationChallengeParticipationReadRepository _locationChallengeParticipationReadRepository;
    private readonly ISocialChallengeExecutionReadRepository _socialChallengeExecutionReadRepository;

    public ExplorerExperienceLoader(
        IExplorerExperienceRepository explorerExperienceRepository,
        IQuizParticipationReadRepository quizParticipationReadRepository,
        ILocationChallengeParticipationReadRepository locationChallengeParticipationReadRepository,
        ISocialChallengeExecutionReadRepository socialChallengeExecutionReadRepository)
    {
        _explorerExperienceRepository = explorerExperienceRepository;
        _quizParticipationReadRepository = quizParticipationReadRepository;
        _locationChallengeParticipationReadRepository = locationChallengeParticipationReadRepository;
        _socialChallengeExecutionReadRepository = socialChallengeExecutionReadRepository;
    }

    // P6: a total that is not kept yet starts with the XP of the participations already in the database,
    // read before the command saves its new reward.
    public async Task<ExplorerExperience> LoadAsync(Guid explorerId)
    {
        var explorerExperience = await _explorerExperienceRepository.GetAsync(explorerId);
        if (explorerExperience is not null)
        {
            return explorerExperience;
        }

        var quizExperience = await _quizParticipationReadRepository.GetExperienceSumAsync(explorerId);
        var locationChallengeExperience = await _locationChallengeParticipationReadRepository.GetExperienceSumAsync(explorerId);
        var socialChallengeExperience = await _socialChallengeExecutionReadRepository.GetExperienceSumAsync(explorerId);

        explorerExperience = new ExplorerExperience(explorerId,
            quizExperience + locationChallengeExperience + socialChallengeExperience);
        _explorerExperienceRepository.Add(explorerExperience);
        return explorerExperience;
    }
}
