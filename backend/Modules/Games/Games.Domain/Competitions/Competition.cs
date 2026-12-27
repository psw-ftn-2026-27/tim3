using Games.Domain.Locations;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Competitions;

public sealed class Competition : AggregateRoot
{
    public const int MinParticipants = 2;
    public const int MinTeamSize = 2;

    public string Name { get; private set; }
    public string Description { get; private set; }
    public CompetitionType Type { get; private set; }
    public CompetitionStatus Status { get; private set; }
    public int ExperienceGained { get; private set; }
    public Location GatheringLocation { get; private set; }
    public int MaxParticipants { get; private set; }
    public int? MaxTeamSize { get; private set; }
    public TimeSpan MaxDuration { get; private set; }

    private Competition()
    {
        Name = null!;
        Description = null!;
        GatheringLocation = null!;
    }

    public Competition(string name, string description, CompetitionType type, int experienceGained,
        Location? gatheringLocation, int maxParticipants, int? maxTeamSize, TimeSpan maxDuration)
        : base(Guid.NewGuid())
    {
        if (!Enum.IsDefined(type))
        {
            throw new DomainException("A competition is either individual or for teams.");
        }
        EnsureValid(name, description, experienceGained, gatheringLocation, maxParticipants, maxDuration);
        EnsureValidTeamSize(type, maxTeamSize);

        Name = name;
        Description = description;
        Type = type;
        Status = CompetitionStatus.Draft;
        ExperienceGained = experienceGained;
        GatheringLocation = gatheringLocation!;
        MaxParticipants = maxParticipants;
        MaxTeamSize = maxTeamSize;
        MaxDuration = maxDuration;
    }

    // The type is fixed at creation, because it decides which challenges may be in the chain.
    // P4, P5: the largest number of people required by a social challenge in the chain, 0 for a chain without them,
    // is the smallest team that can solve the whole chain, so teams cannot be limited to fewer members.
    public void Edit(string name, string description, int experienceGained, Location? gatheringLocation,
        int maxParticipants, int? maxTeamSize, TimeSpan maxDuration, int largestPeopleRequired)
    {
        EnsureDraft("A competition can be changed only while it is a draft.");
        EnsureValid(name, description, experienceGained, gatheringLocation, maxParticipants, maxDuration);
        EnsureValidTeamSize(Type, maxTeamSize);
        if (maxTeamSize < largestPeopleRequired)
        {
            throw new DomainException($"A social challenge in the chain requires {largestPeopleRequired} people, so a team cannot be limited to {maxTeamSize} members.");
        }

        Name = name;
        Description = description;
        ExperienceGained = experienceGained;
        GatheringLocation = gatheringLocation!;
        MaxParticipants = maxParticipants;
        MaxTeamSize = maxTeamSize;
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
        if (peopleRequired > MaxTeamSize)
        {
            throw new DomainException($"The social challenge requires {peopleRequired} people, but a team in this competition has at most {MaxTeamSize} members.");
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

    private static void EnsureValid(string name, string description, int experienceGained, Location? gatheringLocation,
        int maxParticipants, TimeSpan maxDuration)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A competition requires a name.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A competition requires a description.");
        }
        if (experienceGained <= 0)
        {
            throw new DomainException("A competition must award more than 0 experience points for the first place.");
        }
        if (gatheringLocation is null)
        {
            throw new DomainException("A competition requires a gathering location.");
        }
        if (maxParticipants < MinParticipants)
        {
            throw new DomainException($"A competition must allow at least {MinParticipants} participants.");
        }
        if (maxDuration <= TimeSpan.Zero)
        {
            throw new DomainException("A competition requires a maximum duration longer than 0 minutes.");
        }
    }

    private static void EnsureValidTeamSize(CompetitionType type, int? maxTeamSize)
    {
        if (type == CompetitionType.Individual && maxTeamSize is not null)
        {
            throw new DomainException("An individual competition has no maximum team size.");
        }
        if (type == CompetitionType.Team && maxTeamSize is null)
        {
            throw new DomainException("A team competition requires a maximum team size.");
        }
        if (maxTeamSize < MinTeamSize)
        {
            throw new DomainException($"A team competition must allow teams of at least {MinTeamSize} members.");
        }
    }
}
