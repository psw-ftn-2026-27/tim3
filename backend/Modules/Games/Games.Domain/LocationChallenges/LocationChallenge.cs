using Games.Domain.Chains;
using Games.Domain.Locations;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.LocationChallenges;

public sealed class LocationChallenge : AggregateRoot
{
    public const int MinExperienceGained = 1;
    public const int MaxExperienceGained = 7000;

    private readonly List<HiddenPoint> _hiddenPoints = [];

    public string Name { get; private set; }
    public Location StartLocation { get; private set; }
    public int ExperienceGained { get; private set; }
    public ChainMembership? ChainMembership { get; private set; }
    public bool IsForConquest { get; private set; }
    public IReadOnlyList<HiddenPoint> HiddenPoints => _hiddenPoints;

    private LocationChallenge()
    {
        Name = null!;
        StartLocation = null!;
    }

    public LocationChallenge(string name, Location? startLocation, int experienceGained,
        List<HiddenPoint> hiddenPoints, ChainMembership? chainMembership = null)
        : base(Guid.NewGuid())
    {
        EnsureValid(name, startLocation, hiddenPoints);
        EnsureValidExperience(experienceGained, chainMembership);

        Name = name;
        StartLocation = startLocation!;
        ExperienceGained = experienceGained;
        _hiddenPoints.AddRange(hiddenPoints);
        ChainMembership = chainMembership;
    }

    public void Update(string name, Location? startLocation, int experienceGained,
        List<HiddenPoint> hiddenPoints)
    {
        EnsureValid(name, startLocation, hiddenPoints);
        EnsureValidExperience(experienceGained, ChainMembership);

        Name = name;
        StartLocation = startLocation!;
        ExperienceGained = experienceGained;
        _hiddenPoints.Clear();
        _hiddenPoints.AddRange(hiddenPoints);
    }

    public void UseForConquest()
    {
        if (ChainMembership is not null)
        {
            throw new DomainException("A location challenge in a chain cannot be used for conquest.");
        }

        IsForConquest = true;
    }

    public void RemoveFromConquest()
    {
        IsForConquest = false;
    }

    private static void EnsureValid(string name, Location? startLocation, List<HiddenPoint> hiddenPoints)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A location challenge requires a name.");
        }
        if (startLocation is null)
        {
            throw new DomainException("A location challenge requires a start location.");
        }
        if (hiddenPoints.Count == 0)
        {
            throw new DomainException("A location challenge requires at least one hidden point.");
        }
    }

    // Only the placement in a competition brings experience, so a location challenge in its chain awards none of its own.
    private static void EnsureValidExperience(int experienceGained, ChainMembership? chainMembership)
    {
        if (chainMembership?.Kind == ChainKind.Competition)
        {
            if (experienceGained != 0)
            {
                throw new DomainException("A location challenge in a competition does not award experience points of its own.");
            }
            return;
        }
        if (experienceGained < MinExperienceGained || experienceGained > MaxExperienceGained)
        {
            throw new DomainException($"A location challenge must award between {MinExperienceGained} and {MaxExperienceGained} experience points.");
        }
    }
}
