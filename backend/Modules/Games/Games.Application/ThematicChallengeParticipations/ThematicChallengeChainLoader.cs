using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Application.SocialChallenges;
using Games.Application.ThematicChallenges;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;

namespace Games.Application.ThematicChallengeParticipations;

// Activating and solving a challenge from a chain needs its thematic challenge, the explorer's participation
// in it (started and stored here on the first activation) and the IDs of every challenge in the chain. The thematic challenge, quiz, location challenge and
// social challenge services all load the same three, so they share this class. A challenge outside a chain
// has no thematic challenge, so each method returns nothing for it.
public sealed class ThematicChallengeChainLoader
{
    private readonly IThematicChallengeRepository _thematicChallengeRepository;
    private readonly IThematicChallengeParticipationRepository _participationRepository;
    private readonly IQuizRepository _quizRepository;
    private readonly ISocialChallengeRepository _socialChallengeRepository;
    private readonly ILocationChallengeRepository _locationChallengeRepository;

    public ThematicChallengeChainLoader(
        IThematicChallengeRepository thematicChallengeRepository,
        IThematicChallengeParticipationRepository participationRepository,
        IQuizRepository quizRepository,
        ISocialChallengeRepository socialChallengeRepository,
        ILocationChallengeRepository locationChallengeRepository)
    {
        _thematicChallengeRepository = thematicChallengeRepository;
        _participationRepository = participationRepository;
        _quizRepository = quizRepository;
        _socialChallengeRepository = socialChallengeRepository;
        _locationChallengeRepository = locationChallengeRepository;
    }

    public async Task<ThematicChallenge?> GetThematicChallengeAsync(Guid? thematicChallengeId)
    {
        if (thematicChallengeId is null)
        {
            return null;
        }
        return await _thematicChallengeRepository.GetByIdAsync(thematicChallengeId.Value);
    }

    public async Task<ThematicChallengeParticipation?> GetParticipationAsync(Guid explorerId, Guid? thematicChallengeId)
    {
        if (thematicChallengeId is null)
        {
            return null;
        }
        return await _participationRepository.GetAsync(explorerId, thematicChallengeId.Value);
    }

    // The first activation in a thematic challenge starts the explorer's participation in it.
    // Nothing is started for a challenge outside a chain.
    public ThematicChallengeParticipation? StartParticipation(Guid explorerId, Guid? thematicChallengeId)
    {
        if (thematicChallengeId is null)
        {
            return null;
        }
        return new ThematicChallengeParticipation(explorerId, thematicChallengeId.Value);
    }

    // A started participation is stored only once a challenge in it is active, so an explorer who only joins
    // a running social challenge from a chain does not get an empty participation.
    public void StoreIfStarted(ThematicChallengeParticipation? existingParticipation,
        ThematicChallengeParticipation? participation)
    {
        if (existingParticipation is null && participation?.ActiveChallengeId is not null)
        {
            _participationRepository.Add(participation);
        }
    }

    public async Task<List<Guid>> GetChallengeIdsAsync(Guid? thematicChallengeId)
    {
        if (thematicChallengeId is null)
        {
            return [];
        }

        var quizzes = await _quizRepository.GetByThematicChallengeAsync(thematicChallengeId.Value);
        var socialChallenges = await _socialChallengeRepository.GetByThematicChallengeAsync(thematicChallengeId.Value);
        var locationChallenges = await _locationChallengeRepository.GetByThematicChallengeAsync(thematicChallengeId.Value);

        return [.. quizzes.Select(quiz => quiz.Id),
            .. socialChallenges.Select(socialChallenge => socialChallenge.Id),
            .. locationChallenges.Select(locationChallenge => locationChallenge.Id)];
    }
}
