using Shared.Domain;

namespace Games.Domain.Races;

// One explorer in a race: the only member of an individual participant, or one of the members of a team.
// Created and changed only through its race.
public sealed class RaceMember : Entity
{
    public Guid ExplorerId { get; private set; }
    public DateTime? AbandonedAt { get; private set; }
    // Null until the participant finishes, and for a member who abandoned the race.
    public int? ExperienceGained { get; private set; }

    private RaceMember() { }

    internal RaceMember(Guid explorerId) : base(Guid.NewGuid())
    {
        ExplorerId = explorerId;
    }

    internal void Abandon(DateTime now)
    {
        AbandonedAt = now;
    }

    internal void Award(int experienceGained)
    {
        ExperienceGained = experienceGained;
    }
}
