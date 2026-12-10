using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.ExplorerExperiences;

// The total XP of one explorer, kept as a single value (P5). It is no longer derived from the
// participations, so deleting a challenge does not lower it (P7). The explorer is referred to by ID only.
public sealed class ExplorerExperience : AggregateRoot
{
    public Guid ExplorerId { get; private set; }
    public int TotalExperience { get; private set; }

    private ExplorerExperience() { }

    // P6: starts with the XP the explorer gained before the total was kept.
    public ExplorerExperience(Guid explorerId, int startingExperience) : base(Guid.NewGuid())
    {
        if (startingExperience < 0)
        {
            throw new DomainException("Starting experience cannot be negative.");
        }

        ExplorerId = explorerId;
        TotalExperience = startingExperience;
    }

    // P4, P5: zero is allowed, because a quiz without correct answers or an explorer already rewarded today gains 0.
    public void AddExperience(int experience)
    {
        if (experience < 0)
        {
            throw new DomainException("Experience gained cannot be negative.");
        }

        TotalExperience += experience;
    }
}
