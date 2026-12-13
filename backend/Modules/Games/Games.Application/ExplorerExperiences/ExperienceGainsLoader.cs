using Games.Application.LocationChallengeParticipations;
using Games.Application.QuizParticipations;
using Games.Application.SocialChallengeExecutions;
using Games.Application.ThematicChallengeParticipations;
using Games.Domain.ExplorerExperiences;

namespace Games.Application.ExplorerExperiences;

// The progress page and the personal goals both read every XP gain of an explorer, and a gain comes from
// each kind of challenge, so they share this class to load all of them in one place.
public sealed class ExperienceGainsLoader
{
    private readonly IQuizParticipationRepository _quizParticipationRepository;
    private readonly ILocationChallengeParticipationRepository _locationChallengeParticipationRepository;
    private readonly ISocialChallengeExecutionRepository _socialChallengeExecutionRepository;
    private readonly IThematicChallengeParticipationRepository _thematicChallengeParticipationRepository;
    private readonly ExperienceRecord _experienceRecord;

    public ExperienceGainsLoader(
        IQuizParticipationRepository quizParticipationRepository,
        ILocationChallengeParticipationRepository locationChallengeParticipationRepository,
        ISocialChallengeExecutionRepository socialChallengeExecutionRepository,
        IThematicChallengeParticipationRepository thematicChallengeParticipationRepository,
        ExperienceRecord experienceRecord)
    {
        _quizParticipationRepository = quizParticipationRepository;
        _locationChallengeParticipationRepository = locationChallengeParticipationRepository;
        _socialChallengeExecutionRepository = socialChallengeExecutionRepository;
        _thematicChallengeParticipationRepository = thematicChallengeParticipationRepository;
        _experienceRecord = experienceRecord;
    }

    public async Task<IReadOnlyList<ExperienceGain>> LoadAsync(Guid explorerId)
    {
        var quizParticipations = await _quizParticipationRepository.GetByExplorerAsync(explorerId);
        var locationChallengeParticipations = await _locationChallengeParticipationRepository.GetByExplorerAsync(explorerId);
        var socialChallengeExecutions = await _socialChallengeExecutionRepository.GetByExplorerAsync(explorerId);
        var thematicChallengeParticipations = await _thematicChallengeParticipationRepository.GetByExplorerAsync(explorerId);

        return _experienceRecord.Gains(explorerId, quizParticipations, locationChallengeParticipations, socialChallengeExecutions,
            thematicChallengeParticipations);
    }
}
