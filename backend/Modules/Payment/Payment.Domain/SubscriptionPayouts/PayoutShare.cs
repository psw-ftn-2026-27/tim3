namespace Payment.Domain.SubscriptionPayouts;

// The part of one Epic payment that goes to the author of one tour.
public sealed record PayoutShare
{
    public Guid TourId { get; private init; }
    public Guid AuthorId { get; private init; }
    public int AmountInEc { get; private init; }

    private PayoutShare() { }

    internal PayoutShare(Guid tourId, Guid authorId, int amountInEc)
    {
        TourId = tourId;
        AuthorId = authorId;
        AmountInEc = amountInEc;
    }
}
