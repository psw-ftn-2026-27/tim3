namespace Social.Domain.OutingParticipations;

// P7: what one member did with the parcel of one day. A change makes a new progress, which replaces
// the old one in the participation.
public sealed record ParcelProgress
{
    public DateOnly Day { get; private init; }
    public bool IsOpened { get; private init; }
    public bool HasAttempted { get; private init; }
    public bool IsSolved { get; private init; }
    public int WrongAttempts { get; private init; }

    private ParcelProgress() { }

    internal ParcelProgress(DateOnly day)
    {
        Day = day;
    }

    internal ParcelProgress Opened()
    {
        return this with { IsOpened = true };
    }

    internal ParcelProgress Answered(bool isCorrect)
    {
        return this with
        {
            HasAttempted = true,
            IsSolved = isCorrect,
            WrongAttempts = isCorrect ? WrongAttempts : WrongAttempts + 1
        };
    }
}
