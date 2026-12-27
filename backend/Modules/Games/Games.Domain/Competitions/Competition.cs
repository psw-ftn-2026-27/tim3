using Games.Domain.Locations;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Competitions;

public sealed class Competition : AggregateRoot
{
    public CompetitionDetails Details { get; private set; }
    public CompetitionType Type { get; private set; }
    public CompetitionStatus Status { get; private set; }
    public Location GatheringLocation { get; private set; }
    public ParticipantLimits Limits { get; private set; }
    public TimeSpan MaxDuration { get; private set; }

    private Competition()
    {
        Details = null!;
        GatheringLocation = null!;
        Limits = null!;
    }

    public Competition(CompetitionDetails details, CompetitionType type, Location? gatheringLocation,
        ParticipantLimits limits, TimeSpan maxDuration)
        : base(Guid.NewGuid())
    {
        if (!Enum.IsDefined(type))
        {
            throw new DomainException("A competition is either individual or for teams.");
        }
        EnsureValid(gatheringLocation, maxDuration);
        EnsureTeamSizeMatchesType(type, limits);

        Details = details;
        Type = type;
        Status = CompetitionStatus.Draft;
        GatheringLocation = gatheringLocation!;
        Limits = limits;
        MaxDuration = maxDuration;
    }

    // The type is fixed at creation, because it decides which challenges may be in the chain.
    // P4, P5: the largest number of people required by a social challenge in the chain, 0 for a chain without them,
    // is the smallest team that can solve the whole chain, so teams cannot be limited to fewer members.
    public void Edit(CompetitionDetails details, Location? gatheringLocation, ParticipantLimits limits,
        TimeSpan maxDuration, int largestPeopleRequired)
    {
        EnsureDraft("A competition can be changed only while it is a draft.");
        EnsureValid(gatheringLocation, maxDuration);
        EnsureTeamSizeMatchesType(Type, limits);
        if (limits.MaxTeamSize < largestPeopleRequired)
        {
            throw new DomainException($"A social challenge in the chain requires {largestPeopleRequired} people, so a team cannot be limited to {limits.MaxTeamSize} members.");
        }

        Details = details;
        GatheringLocation = gatheringLocation!;
        Limits = limits;
        MaxDuration = maxDuration;
    }

    // P4, P6: guards adding a social challenge to the chain and changing one that is already in it.
    public void EnsureAcceptsSocialChallenge(int peopleRequired)
    {
        EnsureChainEditable();
        if (Type != CompetitionType.Team)
        {
            throw new DomainException("Only a team competition can have social challenges in its chain.");
        }
        if (peopleRequired > Limits.MaxTeamSize)
        {
            throw new DomainException($"The social challenge requires {peopleRequired} people, but a team in this competition has at most {Limits.MaxTeamSize} members.");
        }
    }

    // P6: guards adding a quiz or a location challenge to the chain and changing one that is already in it.
    public void EnsureAcceptsIndividualChallenge()
    {
        EnsureChainEditable();
        if (Type != CompetitionType.Individual)
        {
            throw new DomainException("Only an individual competition can have quizzes and location challenges in its chain.");
        }
    }

    // P7: guards removing a challenge from the chain.
    public void EnsureChainEditable()
    {
        EnsureDraft("The chain of a competition can be changed only while it is a draft.");
    }

    private void EnsureDraft(string errorMessage)
    {
        if (Status != CompetitionStatus.Draft)
        {
            throw new DomainException(errorMessage);
        }
    }

    private static void EnsureValid(Location? gatheringLocation, TimeSpan maxDuration)
    {
        if (gatheringLocation is null)
        {
            throw new DomainException("A competition requires a gathering location.");
        }
        if (maxDuration <= TimeSpan.Zero)
        {
            throw new DomainException("A competition requires a maximum duration longer than 0 minutes.");
        }
    }

    private static void EnsureTeamSizeMatchesType(CompetitionType type, ParticipantLimits limits)
    {
        if (type == CompetitionType.Individual && limits.MaxTeamSize is not null)
        {
            throw new DomainException("An individual competition has no maximum team size.");
        }
        if (type == CompetitionType.Team && limits.MaxTeamSize is null)
        {
            throw new DomainException("A team competition requires a maximum team size.");
        }
    }
}
