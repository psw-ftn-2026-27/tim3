using Shared.Domain.Exceptions;

namespace Games.Domain.Competitions;

// The details a competition is created and edited with: a name, a description and the experience points
// for the first place.
public sealed record CompetitionDetails
{
    public const int MaxNameLength = 200;

    public string Name { get; private init; }
    public string Description { get; private init; }
    public int ExperienceGained { get; private init; }

    private CompetitionDetails()
    {
        Name = null!;
        Description = null!;
    }

    public CompetitionDetails(string name, string description, int experienceGained)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A competition requires a name.");
        }
        if (name.Length > MaxNameLength)
        {
            throw new DomainException($"The name of a competition can have at most {MaxNameLength} characters.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A competition requires a description.");
        }
        if (experienceGained <= 0)
        {
            throw new DomainException("A competition must award more than 0 experience points for the first place.");
        }

        Name = name;
        Description = description;
        ExperienceGained = experienceGained;
    }
}
