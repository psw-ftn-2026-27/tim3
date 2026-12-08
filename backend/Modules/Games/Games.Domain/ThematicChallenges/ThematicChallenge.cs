using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.ThematicChallenges;

public sealed class ThematicChallenge : AggregateRoot
{
    public const int MinExperienceGained = 1;

    public string Name { get; private set; }
    public string? Description { get; private set; }
    public Place Place { get; private set; }
    public string? Image { get; private set; }
    public int ExperienceGained { get; private set; }
    public ThematicChallengeStatus Status { get; private set; }

    // Derived from the place rather than stored, so the kind can never disagree with the place.
    public ThematicChallengeKind Kind => Place.ChallengeKindFor(Place.Kind);

    private ThematicChallenge()
    {
        Name = null!;
        Place = null!;
    }

    public ThematicChallenge(string name, string? description, Place place, int experienceGained, string? image)
        : base(Guid.NewGuid())
    {
        EnsureValid(name, experienceGained);

        Name = name;
        Description = description;
        Place = place;
        ExperienceGained = experienceGained;
        Image = image;
        Status = ThematicChallengeStatus.Draft;
    }

    public void Update(string name, string? description, Place place, int experienceGained, string? image)
    {
        EnsureDraft("A thematic challenge can be changed only while it is a draft.");
        EnsureValid(name, experienceGained);

        Name = name;
        Description = description;
        Place = place;
        ExperienceGained = experienceGained;
        Image = image;
    }

    // Guards adding, changing and removing the challenges in this thematic challenge's chain.
    public void EnsureChainEditable()
    {
        EnsureDraft("The chain of a thematic challenge can be changed only while it is a draft.");
    }

    public void EnsureDeletable()
    {
        EnsureDraft("Only a draft thematic challenge can be deleted.");
    }

    private void EnsureDraft(string errorMessage)
    {
        if (Status != ThematicChallengeStatus.Draft)
        {
            throw new DomainException(errorMessage);
        }
    }

    private static void EnsureValid(string name, int experienceGained)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A thematic challenge requires a name.");
        }
        if (experienceGained < MinExperienceGained)
        {
            throw new DomainException($"A thematic challenge must award at least {MinExperienceGained} experience point.");
        }
    }
}
