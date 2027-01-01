using Games.Application.LocationChallengeParticipations;
using Games.Application.QuizParticipations;
using Games.Application.Races;
using Games.Application.SocialChallengeExecutions;
using Games.Application.ThematicChallengeParticipations;
using Games.Domain.ExplorerExperiences;

namespace Games.Application.ExplorerExperiences;

// The progress page and the personal goals both read every XP gain of an explorer, and a gain comes from
// each kind of challenge and from a competition, so they share this class to load all of them in one place.
public sealed class ExperienceGainsLoader
{
    private readonly IQuizParticipationRepository _quizParticipationRepository;
    private readonly ILocationChallengeParticipationRepository _locationChallengeParticipationRepository;
    private readonly ISocialChallengeExecutionRepository _socialChallengeExecutionRepository;
    private readonly IThematicChallengeParticipationRepository _thematicChallengeParticipationRepository;
    private readonly IRaceRepository _raceRepository;
    private readonly ExperienceRecord _experienceRecord;

    public ExperienceGainsLoader(
        IQuizParticipationRepository quizParticipationRepository,
        ILocationChallengeParticipationRepository locationChallengeParticipationRepository,
        ISocialChallengeExecutionRepository socialChallengeExecutionRepository,
        IThematicChallengeParticipationRepository thematicChallengeParticipationRepository,
        IRaceRepository raceRepository,
        ExperienceRecord experienceRecord)
    {
        _quizParticipationRepository = quizParticipationRepository;
        _locationChallengeParticipationRepository = locationChallengeParticipationRepository;
        _socialChallengeExecutionRepository = socialChallengeExecutionRepository;
        _thematicChallengeParticipationRepository = thematicChallengeParticipationRepository;
        _raceRepository = raceRepository;
        _experienceRecord = experienceRecord;
    }

    public async Task<IReadOnlyList<ExperienceGain>> LoadAsync(Guid explorerId)
    {
        var quizParticipations = await _quizParticipationRepository.GetByExplorerAsync(explorerId);
        var locationChallengeParticipations = await _locationChallengeParticipationRepository.GetByExplorerAsync(explorerId);
        var socialChallengeExecutions = await _socialChallengeExecutionRepository.GetByExplorerAsync(explorerId);
        var thematicChallengeParticipations = await _thematicChallengeParticipationRepository.GetByExplorerAsync(explorerId);
        var races = await _raceRepository.GetByExplorerAsync(explorerId);

        return _experienceRecord.Gains(explorerId, quizParticipations, locationChallengeParticipations, socialChallengeExecutions,
            thematicChallengeParticipations, races);
    }
}
