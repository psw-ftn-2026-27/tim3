using Games.Domain.ExplorerExperiences;
using Games.Domain.Locations;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallengeExecutions;

// Playing a social challenge needs both the challenge (status, period, location, radius,
// people required, XP) and its execution, so the rules that span the two live here.
public sealed class SocialChallengePlay
{
    // P1, P2, P3, P5: returns the execution the explorer is now in, either the current one or a new
    // one when there is none or the current one has expired.
    public SocialChallengeExecution Activate(SocialChallenge challenge, SocialChallengeExecution? currentExecution,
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
        execution ??= new SocialChallengeExecution(challenge.Id, now);

        execution.Join(explorerId, now);
        return execution;
    }

    // P2, P4, P6: records the report and solves the execution once enough explorers are active.
    // The active period is checked on activation only, so a gathering that started in time may finish after it.
    // On a solve, each participant's XP is added to that participant's total experience, one per participant.
    public void Report(SocialChallenge challenge, SocialChallengeExecution execution, Guid explorerId,
        Position position, DateTime now, IReadOnlyCollection<Guid> rewardedToday,
        IReadOnlyCollection<ExplorerExperience> participantExperiences)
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
