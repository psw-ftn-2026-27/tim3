using Games.Domain.Chains;
using Games.Domain.ExplorerExperiences;
using Games.Domain.Locations;
using Games.Domain.ThematicChallengeParticipations;
using Shared.Domain.Exceptions;

namespace Games.Domain.LocationChallenges;

public sealed class LocationChallengeHunt
{
    private const double MaximumActivationDistance = 50;
    private const double MaximumDiscoveryDistance = 5;
    public const double MaximumExtraMetres = 100;

    private readonly ThematicChallengePlay _thematicChallengePlay;

    public LocationChallengeHunt(ThematicChallengePlay thematicChallengePlay)
    {
        _thematicChallengePlay = thematicChallengePlay;
    }

    // The explorer's participations are those in location challenges of the same thematic challenge, or outside
    // chains for a challenge outside a chain, so at most one location challenge is active in each of them (P3).
    // The chain is null for a challenge outside a chain.
    // Returns the explorer's participation: a new one, or the active one of this challenge when it is resumed.
    public LocationChallengeParticipation Activate(Guid explorerId, LocationChallenge challenge,
        IReadOnlyList<LocationChallengeParticipation> explorerParticipations, ThematicChallengeChain? chain,
        Location position, double extraMetres, DateTime now)
    {
        // A location challenge has no status, so one from a competition is refused here until a competition can be played.
        if (challenge.ChainMembership?.Kind == ChainKind.Competition)
        {
            throw new DomainException("A location challenge from a competition can be solved only in that competition.");
        }
        // P8: entering the challenge that is already active resumes it with the same circle and discovered points.
        var activeParticipation = explorerParticipations.FirstOrDefault(participation =>
            participation.LocationChallengeId == challenge.Id
            && participation.Status == LocationChallengeParticipationStatus.Active);
        if (activeParticipation is null)
        {
            EnsureCanStart(challenge, explorerParticipations, position, extraMetres);
        }
        _thematicChallengePlay.ActivateChainChallenge(challenge.ChainMembership?.ThematicChallengeId, challenge.Id, chain, now);

        return activeParticipation ?? new LocationChallengeParticipation(explorerId, challenge.Id,
            SearchCircleOf(challenge, extraMetres));
    }

    public void CheckLocation(LocationChallenge challenge, LocationChallengeParticipation participation,
        ExplorerExperience explorerExperience, ThematicChallengeChain? chain, Location position, DateTime time)
    {
        if (participation.LocationChallengeId != challenge.Id)
        {
            throw new DomainException("The participation does not belong to this location challenge.");
        }
        participation.EnsureCanContinue();
        _thematicChallengePlay.EnsureNotExpired(challenge.ChainMembership?.ThematicChallengeId, chain, time);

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
            _thematicChallengePlay.RecordSolved(challenge.ChainMembership?.ThematicChallengeId, challenge.Id, explorerExperience, chain, time);
        }
    }

    // A new hunt starts near the start location, for a challenge not solved yet, while no other
    // location challenge is active, with a search circle enlarged by an allowed amount.
    private static void EnsureCanStart(LocationChallenge challenge,
        IReadOnlyList<LocationChallengeParticipation> explorerParticipations, Location position, double extraMetres)
    {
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
            throw new DomainException("Only one location challenge can be active at a time in a thematic challenge, and one outside them.");
        }
        if (extraMetres < 0 || extraMetres > MaximumExtraMetres)
        {
            throw new DomainException($"A search circle can be enlarged by between 0 and {MaximumExtraMetres} m.");
        }
    }

    // The search circle is centred on the start location and reaches the farthest hidden point, plus the extra metres.
    private static SearchCircle SearchCircleOf(LocationChallenge challenge, double extraMetres)
    {
        var farthestPointDistance = challenge.HiddenPoints
            .Max(hiddenPoint => challenge.StartLocation.DistanceTo(hiddenPoint.Location));
        return new SearchCircle(challenge.StartLocation, farthestPointDistance + extraMetres);
    }
}
