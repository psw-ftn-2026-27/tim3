using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

// One thing to bring and every reason for it, the weather first and then the tour.
public sealed record PackingItem
{
    public PackingItemKind Kind { get; }
    public IReadOnlyList<PackingReason> Reasons { get; }

    public PackingItem(PackingItemKind kind, List<PackingReason> reasons)
    {
        if (reasons.Count == 0)
        {
            throw new DomainException("A packing item requires at least one reason.");
        }

        Kind = kind;
        Reasons = reasons;
    }
}
