using Games.Domain.SocialChallenges;
using Games.Domain.ThematicChallengeParticipations;
using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallengeExecutions;

// Deactivating a social challenge from a chain changes both its execution and the explorer's participation in the
// thematic challenge, so the rule that spans the three lives here.
public sealed class SocialChallengeDeactivation
{
    // P9 of thematic challenge solving: the explorer who started the execution from a thematic challenge
    // deactivates both the execution and the active challenge in the participation. A challenge activated in
    // the circle but not started yet has no execution, and nobody has gathered for it, so only the
    // participation changes.
    public void Deactivate(SocialChallenge challenge, SocialChallengeExecution? execution,
        ThematicChallengeParticipation participation, Guid explorerId, DateTime now)
    {
        if (participation.ExplorerId != explorerId || participation.ThematicChallengeId != challenge.ChainMembership?.ThematicChallengeId
            || participation.ActiveChallengeId != challenge.Id)
        {
            throw new DomainException("This social challenge is not active in your thematic challenge.");
        }

        if (execution is not null)
        {
            if (execution.ChallengeId != challenge.Id)
            {
                throw new DomainException("The execution belongs to another social challenge.");
            }
            execution.Deactivate(explorerId, challenge.Gathering.PeopleRequired, now);
        }
        participation.Deactivate();
    }
}
