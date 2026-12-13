using Games.Domain.ExplorerExperiences;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.ThematicChallengeParticipations;

// Solving a challenge from a chain needs both the thematic challenge (status, deadline, bonus) and the explorer's
// participation, so the rules that span the two live here. The quiz, location challenge and social challenge
// call it from their own rules, passing the thematic challenge their challenge belongs to; a challenge outside
// a chain has none, and then nothing happens here.
public sealed class ThematicChallengePlay
{
    // P1, P2, P6, P7: a challenge from a chain becomes the active one in the explorer's participation only once it
    // is really started, so its type calls this after its own rules.
    public void ActivateChainChallenge(Guid? challengeThematicChallengeId, Guid challengeId, ThematicChallengeChain? chain,
        DateTime now)
    {
        if (challengeThematicChallengeId is null)
        {
            return;
        }
        if (chain is null || chain.ThematicChallenge.Id != challengeThematicChallengeId)
        {
            throw new DomainException("This challenge is not in an available thematic challenge.");
        }

        Activate(chain.ThematicChallenge, chain.Participation, challengeId, now);
    }

    // P1, P6: only in a published thematic challenge that has not expired. The challenge that is already active
    // stays active, so the explorer can return to it.
    public void Activate(ThematicChallenge thematicChallenge, ThematicChallengeParticipation participation,
        Guid challengeId, DateTime now)
    {
        if (participation.ThematicChallengeId != thematicChallenge.Id)
        {
            throw new DomainException("The participation belongs to another thematic challenge.");
        }
        if (thematicChallenge.Status != ThematicChallengeStatus.Published || thematicChallenge.IsExpiredAt(now))
        {
            throw new DomainException("This thematic challenge is not available.");
        }
        if (participation.ActiveChallengeId == challengeId)
        {
            return;
        }

        participation.Activate(challengeId);
    }

    // P6: from the moment its thematic challenge expires, a challenge from its chain cannot be solved any more.
    public void EnsureNotExpired(Guid? challengeThematicChallengeId, ThematicChallengeChain? chain, DateTime now)
    {
        if (challengeThematicChallengeId is null)
        {
            return;
        }
        if (chain is null || chain.ThematicChallenge.Id != challengeThematicChallengeId
            || chain.ThematicChallenge.IsExpiredAt(now))
        {
            throw new DomainException("The thematic challenge of this challenge has expired.");
        }
    }

    // P4, P5: a solved challenge from a chain is solved in the explorer's participation as well, and the bonus for
    // a completed chain is added to that explorer's total experience.
    public void RecordSolved(Guid? challengeThematicChallengeId, Guid challengeId, ExplorerExperience explorerExperience,
        ThematicChallengeChain? chain, DateTime now)
    {
        if (challengeThematicChallengeId is null)
        {
            return;
        }
        if (chain is null || chain.ThematicChallenge.Id != challengeThematicChallengeId
            || chain.Participation.ThematicChallengeId != challengeThematicChallengeId
            || chain.Participation.ExplorerId != explorerExperience.ExplorerId)
        {
            throw new DomainException("This challenge is not active in the explorer's thematic challenge.");
        }

        var participation = chain.Participation;
        participation.RecordSolved(challengeId, chain.ChallengeIds, chain.ThematicChallenge.ExperienceGained, now);
        if (participation.Status == ThematicChallengeParticipationStatus.Solved)
        {
            explorerExperience.AddExperience(participation.ExperienceGained ?? 0);
        }
    }
}
