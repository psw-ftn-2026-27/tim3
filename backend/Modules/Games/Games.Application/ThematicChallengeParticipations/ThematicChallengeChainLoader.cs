using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Application.SocialChallenges;
using Games.Application.ThematicChallenges;
using Games.Domain.ThematicChallengeParticipations;

namespace Games.Application.ThematicChallengeParticipations;

// Activating and solving a challenge from a chain needs its thematic challenge, the explorer's participation in it
// (started and stored here on the first activation) and the IDs of every challenge in the chain. The quiz, location
// challenge and social challenge services all load the same three as one ThematicChallengeChain, so they share this
// class. A challenge outside a chain has no thematic challenge, so it gets no chain.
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

    // The explorer's chain for a challenge from a thematic challenge, or null for a challenge outside a chain.
    // The first activation in a thematic challenge starts the explorer's participation, which is not stored yet.
    public async Task<ThematicChallengeChain?> LoadAsync(Guid explorerId, Guid? thematicChallengeId)
    {
        if (thematicChallengeId is null)
        {
            return null;
        }
        var thematicChallenge = await _thematicChallengeRepository.GetByIdAsync(thematicChallengeId.Value);
        if (thematicChallenge is null)
        {
            return null;
        }
        var participation = await _participationRepository.GetAsync(explorerId, thematicChallenge.Id)
            ?? new ThematicChallengeParticipation(explorerId, thematicChallenge.Id);

        return new ThematicChallengeChain(thematicChallenge, participation, await GetChallengeIdsAsync(thematicChallenge.Id));
    }

    // A started participation is stored only once a challenge in it is active, so an explorer who only joins
    // a running social challenge from a chain does not get an empty participation.
    public async Task StoreIfStartedAsync(ThematicChallengeChain? chain)
    {
        if (chain?.Participation.ActiveChallengeId is null)
        {
            return;
        }
        var stored = await _participationRepository.GetAsync(chain.Participation.ExplorerId, chain.ThematicChallenge.Id);
        if (stored is null)
        {
            _participationRepository.Add(chain.Participation);
        }
    }

    private async Task<List<Guid>> GetChallengeIdsAsync(Guid thematicChallengeId)
    {
        var quizzes = await _quizRepository.GetByThematicChallengeAsync(thematicChallengeId);
        var socialChallenges = await _socialChallengeRepository.GetByThematicChallengeAsync(thematicChallengeId);
        var locationChallenges = await _locationChallengeRepository.GetByThematicChallengeAsync(thematicChallengeId);

        return [.. quizzes.Select(quiz => quiz.Id),
            .. socialChallenges.Select(socialChallenge => socialChallenge.Id),
            .. locationChallenges.Select(locationChallenge => locationChallenge.Id)];
    }
}
