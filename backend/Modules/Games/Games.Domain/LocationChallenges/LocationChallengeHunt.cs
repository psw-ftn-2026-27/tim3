using Games.Domain.ExplorerExperiences;
using Games.Domain.Locations;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.LocationChallenges;

public sealed class LocationChallengeHunt
{
    private const double MaximumActivationDistance = 50;
    private const double MaximumDiscoveryDistance = 5;
    public const double MaximumExtraMetres = 100;

    private readonly ThematicChallengePlay _thematicChallengePlay = new();

    // The thematic challenge and the explorer's participation in it are null for a challenge outside a chain.
    // Returns the explorer's participation: a new one, or the active one of this challenge when it is resumed.
    public LocationChallengeParticipation Activate(Guid explorerId, LocationChallenge challenge,
        IReadOnlyList<LocationChallengeParticipation> explorerParticipations, ThematicChallenge? thematicChallenge,
        ThematicChallengeParticipation? thematicParticipation, Location position, double extraMetres, DateTime now)
    {
        // P8: entering the challenge that is already active resumes it with the same circle and discovered points.
        var activeParticipation = explorerParticipations.FirstOrDefault(participation =>
            participation.LocationChallengeId == challenge.Id
            && participation.Status == LocationChallengeParticipationStatus.Active);
        if (activeParticipation is not null)
        {
            ActivateInThematicChallenge(challenge, thematicChallenge, thematicParticipation, now);
            return activeParticipation;
        }
        if (position.DistanceTo(challenge.StartLocation) > MaximumActivationDistance)
        {
            throw new DomainException($"A location challenge can be activated only within {MaximumActivationDistance} m of its start location.");
        }
        if (explorerParticipations.Any(participation => participation.LocationChallengeId == challenge.Id
            && participation.Status == LocationChallengeParticipationStatus.Solved))
        {
            throw new DomainException("A solved location challenge cannot be activated again.");
        }
        if (explorerParticipations.Any(participation => participation.Status == LocationChallengeParticipationStatus.Active))
        {
            throw new DomainException("Only one location challenge can be active at a time.");
        }
        if (extraMetres < 0 || extraMetres > MaximumExtraMetres)
        {
            throw new DomainException($"A search circle can be enlarged by between 0 and {MaximumExtraMetres} m.");
        }

        var farthestPointDistance = challenge.HiddenPoints
            .Max(hiddenPoint => challenge.StartLocation.DistanceTo(hiddenPoint.Location));
        var searchCircle = new SearchCircle(challenge.StartLocation, farthestPointDistance + extraMetres);
        ActivateInThematicChallenge(challenge, thematicChallenge, thematicParticipation, now);

        return new LocationChallengeParticipation(explorerId, challenge.Id, searchCircle);
    }

    public void CheckLocation(LocationChallenge challenge, LocationChallengeParticipation participation,
        ExplorerExperience explorerExperience, ThematicChallenge? thematicChallenge,
        ThematicChallengeParticipation? thematicParticipation, IReadOnlyCollection<Guid> chainChallengeIds,
        Location position, DateTime time)
    {
        if (participation.LocationChallengeId != challenge.Id)
        {
            throw new DomainException("The participation does not belong to this location challenge.");
        }
        participation.EnsureCanContinue();
        EnsureThematicChallengeNotExpired(challenge, thematicChallenge, time);

        var discoveredPoint = challenge.HiddenPoints.FirstOrDefault(hiddenPoint =>
            !participation.DiscoveredPointIds.Contains(hiddenPoint.Id)
            && position.DistanceTo(hiddenPoint.Location) <= MaximumDiscoveryDistance);
        if (discoveredPoint is null)
        {
            throw new DomainException("You are not at any hidden location of this challenge.");
        }

        participation.Discover(discoveredPoint.Id, challenge.HiddenPoints.Count,
            challenge.ExperienceGained, time);

        // Discovering the last point solves the challenge, and its XP is added to the explorer's total experience.
        if (participation.Status == LocationChallengeParticipationStatus.Solved)
        {
            explorerExperience.AddExperience(challenge.ExperienceGained);
            RecordSolvedInThematicChallenge(challenge, explorerExperience, thematicChallenge, thematicParticipation,
                chainChallengeIds, time);
        }
    }

    // P2, P6, P7: a location challenge from a chain becomes the active challenge in the explorer's participation
    // only once it is really started, so this runs after the location challenge's own rules.
    private void ActivateInThematicChallenge(LocationChallenge challenge, ThematicChallenge? thematicChallenge,
        ThematicChallengeParticipation? thematicParticipation, DateTime now)
    {
        if (challenge.ThematicChallengeId is null)
        {
            return;
        }
        if (thematicChallenge is null || thematicChallenge.Id != challenge.ThematicChallengeId || thematicParticipation is null)
        {
            throw new DomainException("This location challenge is not in an available thematic challenge.");
        }

        _thematicChallengePlay.Activate(thematicChallenge, thematicParticipation, challenge.Id, now);
    }

    // P6: from the moment its thematic challenge expires, a location challenge from a chain cannot be solved any more.
    private static void EnsureThematicChallengeNotExpired(LocationChallenge challenge, ThematicChallenge? thematicChallenge,
        DateTime now)
    {
        if (challenge.ThematicChallengeId is null)
        {
            return;
        }
        if (thematicChallenge is null || thematicChallenge.Id != challenge.ThematicChallengeId
            || thematicChallenge.IsExpiredAt(now))
        {
            throw new DomainException("The thematic challenge of this location challenge has expired.");
        }
    }

    // P4, P5: a solved location challenge from a chain is solved in the explorer's participation as well,
    // and the bonus for a completed chain is added to the explorer's total experience.
    private static void RecordSolvedInThematicChallenge(LocationChallenge challenge, ExplorerExperience explorerExperience,
        ThematicChallenge? thematicChallenge, ThematicChallengeParticipation? thematicParticipation,
        IReadOnlyCollection<Guid> chainChallengeIds, DateTime time)
    {
        if (challenge.ThematicChallengeId is null)
        {
            return;
        }
        if (thematicChallenge is null || thematicChallenge.Id != challenge.ThematicChallengeId
            || thematicParticipation is null || thematicParticipation.ThematicChallengeId != challenge.ThematicChallengeId)
        {
            throw new DomainException("This location challenge is not active in its thematic challenge.");
        }

        thematicParticipation.RecordSolved(challenge.Id, chainChallengeIds, thematicChallenge.ExperienceGained, time);
        if (thematicParticipation.Status == ThematicChallengeParticipationStatus.Solved)
        {
            explorerExperience.AddExperience(thematicParticipation.ExperienceGained ?? 0);
        }
    }
}
