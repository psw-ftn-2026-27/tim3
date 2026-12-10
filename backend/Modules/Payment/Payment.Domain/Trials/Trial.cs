using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Trials;

// A buyer's free trial of a tour. The number of free parts is copied from the offer when the trial
// starts, so a later change of the offer does not change it. For a tour, one part is one key point.
public sealed class Trial : AggregateRoot
{
    public const int DurationInDays = 7;

    public Guid BuyerId { get; private set; }
    public Guid TourId { get; private set; }
    public int FreeParts { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    private Trial() { }

    public Trial(Guid buyerId, Guid tourId, int freeParts, DateTime startedAt) : base(Guid.NewGuid())
    {
        if (buyerId == Guid.Empty || tourId == Guid.Empty)
        {
            throw new DomainException("A trial must have a buyer and a tour.");
        }

        BuyerId = buyerId;
        TourId = tourId;
        FreeParts = freeParts;
        StartedAt = startedAt;
        ExpiresAt = startedAt.AddDays(DurationInDays);
    }

    // Whether the trial has expired is computed when it is read, never stored.
    public bool IsActiveAt(DateTime moment)
    {
        return moment < ExpiresAt;
    }
}
