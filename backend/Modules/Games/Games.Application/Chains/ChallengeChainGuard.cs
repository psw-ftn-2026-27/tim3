using Games.Application.Competitions;
using Games.Application.ThematicChallenges;
using Games.Domain.Chains;
using Games.Domain.Competitions;
using Shared.Domain.Exceptions;

namespace Games.Application.Chains;

// A challenge in a chain is added, changed and removed only if the thematic challenge or competition that owns the
// chain allows it. The quiz, social challenge and location challenge services all ask that question, so they share
// this class, which finds the owner of the chain and asks it. A challenge outside a chain has no owner to ask.
public sealed class ChallengeChainGuard
{
    private readonly IThematicChallengeRepository _thematicChallengeRepository;
    private readonly ICompetitionRepository _competitionRepository;

    public ChallengeChainGuard(
        IThematicChallengeRepository thematicChallengeRepository,
        ICompetitionRepository competitionRepository)
    {
        _thematicChallengeRepository = thematicChallengeRepository;
        _competitionRepository = competitionRepository;
    }

    // Asked before a social challenge is created in a chain or changed, with the people it will require.
    public async Task EnsureAcceptsSocialChallengeAsync(ChainMembership? membership, int peopleRequired)
    {
        if (membership?.Kind == ChainKind.Competition)
        {
            var competition = await GetCompetitionAsync(membership.ChainId);
            competition.EnsureAcceptsSocialChallenge(peopleRequired);
            return;
        }

        await EnsureEditableAsync(membership);
    }

    // Asked before a quiz or a location challenge is created in a chain or changed.
    public async Task EnsureAcceptsIndividualChallengeAsync(ChainMembership? membership)
    {
        if (membership?.Kind == ChainKind.Competition)
        {
            var competition = await GetCompetitionAsync(membership.ChainId);
            competition.EnsureAcceptsIndividualChallenge();
            return;
        }

        await EnsureEditableAsync(membership);
    }

    // Asked before any challenge is deleted, which removes it from its chain.
    public async Task EnsureEditableAsync(ChainMembership? membership)
    {
        if (membership is null)
        {
            return;
        }
        if (membership.Kind == ChainKind.Competition)
        {
            var competition = await GetCompetitionAsync(membership.ChainId);
            competition.EnsureChainEditable();
            return;
        }

        var thematicChallenge = await _thematicChallengeRepository.GetByIdAsync(membership.ChainId);
        if (thematicChallenge is null)
        {
            throw new NotFoundException($"Thematic challenge {membership.ChainId} does not exist.");
        }
        thematicChallenge.EnsureChainEditable();
    }

    private async Task<Competition> GetCompetitionAsync(Guid competitionId)
    {
        var competition = await _competitionRepository.GetByIdAsync(competitionId);
        if (competition is null)
        {
            throw new NotFoundException($"Competition {competitionId} does not exist.");
        }
        return competition;
    }
}
