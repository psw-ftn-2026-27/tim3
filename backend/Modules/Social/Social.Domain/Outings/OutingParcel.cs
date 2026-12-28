using Shared.Domain.Exceptions;

namespace Social.Domain.Outings;

// The parcel members open on one day before the outing. Which days an outing needs is checked by
// the outing, which knows its departure date.
public sealed record OutingParcel
{
    public DateOnly Day { get; private init; }
    public Puzzle Puzzle { get; private init; }

    private OutingParcel()
    {
        Puzzle = null!;
    }

    public OutingParcel(DateOnly day, Puzzle puzzle)
    {
        // The puzzle checks its own rules when it is created.
        if (puzzle is null)
        {
            throw new DomainException("A parcel requires a puzzle.");
        }

        Day = day;
        Puzzle = puzzle;
    }
}
