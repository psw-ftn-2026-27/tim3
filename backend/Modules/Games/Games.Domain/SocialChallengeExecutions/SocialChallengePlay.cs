using Games.Domain.ExplorerExperiences;
using Games.Domain.Locations;
using Games.Domain.SocialChallenges;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallengeExecutions;

// Playing a social challenge needs both the challenge (status, period, location, radius,
// people required, XP) and its execution, so the rules that span the two live here.
public sealed class SocialChallengePlay
{
    private readonly ThematicChallengePlay _thematicChallengePlay = new();

    // P1, P2, P3, P5: returns the execution the explorer is now in, either the current one or a new
    // one when there is none or the current one has expired.
    // The thematic challenge and the explorer's participation in it are null for a challenge outside a chain.
    public SocialChallengeExecution Activate(SocialChallenge challenge, SocialChallengeExecution? currentExecution,
        ThematicChallenge? thematicChallenge, ThematicChallengeParticipation? thematicParticipation,
        Guid explorerId, Position position, DateTime now)
    {
        if (currentExecution is not null)
        {
            EnsureSameChallenge(challenge, currentExecution);
        }
        EnsureCanActivate(challenge, position, now);

        var execution = currentExecution;
        if (execution is not null && execution.IsExpired(now))
        {
            execution.Expire(now);
            execution = null;
        }
        if (execution is null)
        {
            ActivateInThematicChallenge(challenge, thematicChallenge, thematicParticipation, explorerId, now);
            execution = new SocialChallengeExecution(challenge.Id, explorerId, now);
        }

        execution.Join(explorerId, now);
        return execution;
    }

    // P2, P4, P6: records the report and solves the execution once enough explorers are active.
    // The active period is checked on activation only, so a gathering that started in time may finish after it.
    // On a solve, each participant's XP is added to that participant's total experience, one per participant.
    // For a challenge from a chain, the starter's participation in the thematic challenge is passed as well.
    public void Report(SocialChallenge challenge, SocialChallengeExecution execution, Guid explorerId,
        Position position, DateTime now, IReadOnlyCollection<Guid> rewardedToday,
        IReadOnlyCollection<ExplorerExperience> participantExperiences, ThematicChallenge? thematicChallenge,
        ThematicChallengeParticipation? starterParticipation, IReadOnlyCollection<Guid> chainChallengeIds)
    {
        EnsureSameChallenge(challenge, execution);
        var location = PlayableLocationOf(challenge);
        position.EnsureFresh(now);

        var inRange = position.Location.DistanceTo(location) <= challenge.Gathering.Radius;
        execution.Report(explorerId, inRange, now);

        if (execution.ActiveCount(now) >= challenge.Gathering.PeopleRequired)
        {
            execution.Solve(now, challenge.Completion.ExperienceGained, rewardedToday);
            foreach (var participant in execution.Participants)
            {
                participantExperiences.Single(experience => experience.ExplorerId == participant.ExplorerId)
                    .AddExperience(participant.ExperienceGained ?? 0);
            }
            RecordSolvedInThematicChallenge(challenge, execution, participantExperiences, thematicChallenge,
                starterParticipation, chainChallengeIds, now);
        }
    }

    // P9 of thematic challenge solving: the explorer who started the execution from a thematic challenge
    // deactivates both the execution and the active challenge in the participation. A challenge activated in
    // the circle but not started yet has no execution, and nobody has gathered for it, so only the
    // participation changes.
    public void Deactivate(SocialChallenge challenge, SocialChallengeExecution? execution,
        ThematicChallengeParticipation participation, Guid explorerId, DateTime now)
    {
        if (participation.ExplorerId != explorerId || participation.ThematicChallengeId != challenge.ThematicChallengeId
            || participation.ActiveChallengeId != challenge.Id)
        {
            throw new DomainException("This social challenge is not active in your thematic challenge.");
        }

        if (execution is not null)
        {
            EnsureSameChallenge(challenge, execution);
            execution.Deactivate(explorerId, challenge.Gathering.PeopleRequired, now);
        }
        participation.Deactivate();
    }

    // P2, P6, P7, P8 of thematic challenge solving: starting an execution of a challenge from a chain makes it the
    // active challenge in the starter's participation; anyone else may only join an execution that is running.
    private void ActivateInThematicChallenge(SocialChallenge challenge, ThematicChallenge? thematicChallenge,
        ThematicChallengeParticipation? thematicParticipation, Guid explorerId, DateTime now)
    {
        if (challenge.ThematicChallengeId is null)
        {
            return;
        }
        if (thematicChallenge is null || thematicChallenge.Id != challenge.ThematicChallengeId
            || thematicParticipation is null || thematicParticipation.ExplorerId != explorerId)
        {
            throw new DomainException("This social challenge is not in an available thematic challenge.");
        }

        _thematicChallengePlay.Activate(thematicChallenge, thematicParticipation, challenge.Id, now);
    }

    // P8 of thematic challenge solving: XP goes to every participant, but only the explorer who started the
    // execution progresses in the chain, and the bonus for a completed chain is added to that explorer's total.
    private static void RecordSolvedInThematicChallenge(SocialChallenge challenge, SocialChallengeExecution execution,
        IReadOnlyCollection<ExplorerExperience> participantExperiences, ThematicChallenge? thematicChallenge,
        ThematicChallengeParticipation? starterParticipation, IReadOnlyCollection<Guid> chainChallengeIds, DateTime now)
    {
        if (challenge.ThematicChallengeId is null)
        {
            return;
        }
        if (thematicChallenge is null || thematicChallenge.Id != challenge.ThematicChallengeId
            || starterParticipation is null || starterParticipation.ThematicChallengeId != challenge.ThematicChallengeId
            || starterParticipation.ExplorerId != execution.StartedBy)
        {
            throw new DomainException("This social challenge is not active in the thematic challenge of the explorer who started it.");
        }
        // P6: after its thematic challenge expires, the social challenge still pays every participant by its own
        // rules, but the starter no longer progresses in the chain.
        if (thematicChallenge.IsExpiredAt(now))
        {
            return;
        }

        starterParticipation.RecordSolved(challenge.Id, chainChallengeIds, thematicChallenge.ExperienceGained, now);
        if (starterParticipation.Status == ThematicChallengeParticipationStatus.Solved)
        {
            participantExperiences.Single(experience => experience.ExplorerId == execution.StartedBy)
                .AddExperience(starterParticipation.ExperienceGained ?? 0);
        }
    }

    // P1, P2: the explorer activates only during the active period, from inside the gathering circle,
    // with a fresh position.
    private static void EnsureCanActivate(SocialChallenge challenge, Position position, DateTime now)
    {
        var location = PlayableLocationOf(challenge);
        position.EnsureFresh(now);
        if (!challenge.ActivePeriod.Contains(now))
        {
            throw new DomainException("This social challenge is not active at this time of day.");
        }
        if (position.Location.DistanceTo(location) > challenge.Gathering.Radius)
        {
            throw new DomainException("You are outside the gathering circle.");
        }
    }

    // Only a published challenge with a location can be activated or reported on.
    private static Location PlayableLocationOf(SocialChallenge challenge)
    {
        if (challenge.Status != SocialChallengeStatus.Published || challenge.Location is null)
        {
            throw new DomainException("This social challenge is not available.");
        }
        return challenge.Location;
    }

    private static void EnsureSameChallenge(SocialChallenge challenge, SocialChallengeExecution execution)
    {
        if (execution.ChallengeId != challenge.Id)
        {
            throw new DomainException("The execution belongs to another social challenge.");
        }
    }
}
