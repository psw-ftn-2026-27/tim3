using Games.Domain.ExplorerExperiences;
using Games.Domain.Locations;
using Games.Domain.Races;
using Games.Domain.SocialChallenges;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallengeExecutions;

// Playing a social challenge needs both the challenge (status, period, location, radius,
// people required, XP) and its execution, so the rules that span the two live here.
public sealed class SocialChallengePlay
{
    private readonly ThematicChallengePlay _thematicChallengePlay;
    private readonly CompetitionRace _competitionRace;

    public SocialChallengePlay(ThematicChallengePlay thematicChallengePlay, CompetitionRace competitionRace)
    {
        _thematicChallengePlay = thematicChallengePlay;
        _competitionRace = competitionRace;
    }

    // P1, P2, P3, P5: returns the execution the explorer is now in, either the current one or a new
    // one when there is none or the current one has expired.
    // The thematic challenge and the explorer's participation in it are null for a challenge outside a chain.
    // The lobby is null for a challenge outside a race, and the race is then the one the explorer is in now.
    // P10 of racing: in a race the current execution is that of the explorer's own team.
    public SocialChallengeExecution Activate(SocialChallenge challenge, SocialChallengeExecution? currentExecution,
        ThematicChallengeChain? chain, Guid? lobbyId, Race? race, Guid explorerId, Position position, DateTime now)
    {
        if (currentExecution is not null)
        {
            EnsureSameChallenge(challenge, currentExecution);
        }
        _competitionRace.EnsureCanActivate(challenge.ChainMembership, challenge.Id, lobbyId, race, explorerId, now);
        var teamId = lobbyId is null ? null : race?.ParticipantOf(explorerId)?.TeamId;
        if (currentExecution is not null)
        {
            EnsureSameTeam(currentExecution, teamId);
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
            _thematicChallengePlay.ActivateChainChallenge(challenge.ChainMembership?.ThematicChallengeId, challenge.Id, chain, now);
            execution = new SocialChallengeExecution(challenge.Id, explorerId, now, teamId);
        }

        execution.Join(explorerId, now);
        return execution;
    }

    // P2, P4, P6: records the report and solves the execution once enough explorers are active.
    // The active period is checked on activation only, so a gathering that started in time may finish after it.
    // On a solve, each participant's XP is added to that participant's total experience, one per participant.
    // For a challenge from a chain, the chain is the one of the explorer who started the execution.
    // The run is null for a challenge solved outside a race.
    public void Report(SocialChallenge challenge, SocialChallengeExecution execution, Guid explorerId,
        Position position, DateTime now, IReadOnlyCollection<Guid> rewardedToday,
        IReadOnlyCollection<ExplorerExperience> participantExperiences, ThematicChallengeChain? starterChain,
        CompetitionRun? run)
    {
        EnsureSameChallenge(challenge, execution);
        _competitionRace.EnsureCanSolve(challenge.ChainMembership, challenge.Id, run, explorerId, now);
        EnsureSameTeam(execution, run?.Race.ParticipantOf(explorerId)?.TeamId);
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
            RecordSolvedInThematicChallenge(challenge, execution, participantExperiences, starterChain, now);
            _competitionRace.RecordSolved(challenge.Id, run, explorerId, now);
        }
    }

    // P4, P5, P6 of thematic challenge solving: the solve counts in the chain of the explorer who started the
    // execution, and that explorer gets the bonus for a completed chain. After its thematic challenge expires,
    // the social challenge still pays every participant by its own rules, but the starter no longer progresses.
    private void RecordSolvedInThematicChallenge(SocialChallenge challenge, SocialChallengeExecution execution,
        IReadOnlyCollection<ExplorerExperience> participantExperiences, ThematicChallengeChain? starterChain, DateTime now)
    {
        if (challenge.ChainMembership?.ThematicChallengeId is null || starterChain?.ThematicChallenge.IsExpiredAt(now) == true)
        {
            return;
        }

        var starterExperience = participantExperiences.Single(experience => experience.ExplorerId == execution.StartedBy);
        _thematicChallengePlay.RecordSolved(challenge.ChainMembership?.ThematicChallengeId, challenge.Id, starterExperience, starterChain, now);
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

    private static void EnsureSameTeam(SocialChallengeExecution execution, Guid? teamId)
    {
        if (execution.TeamId != teamId)
        {
            throw new DomainException("The execution belongs to another team.");
        }
    }

    private static void EnsureSameChallenge(SocialChallenge challenge, SocialChallengeExecution execution)
    {
        if (execution.ChallengeId != challenge.Id)
        {
            throw new DomainException("The execution belongs to another social challenge.");
        }
    }
}
