using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.ThematicChallengeParticipations;

// Activating a challenge in a thematic challenge needs both the thematic challenge (status, deadline)
// and the explorer's participation, so the rules that span the two live here. The quiz, location challenge
// and social challenge activations call it once their own rules pass, so a challenge from a chain becomes
// active only when it is really started, in the same transaction.
public sealed class ThematicChallengePlay
{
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
}
