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
    public DateTime? ConvertedAt { get; private set; }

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
        return StatusAt(moment) == TrialPhase.Active;
    }

    // P1: buying the tour while the trial is active converts it. P3: a converted or expired trial does not change.
    public void Convert(DateTime purchasedAt)
    {
        if (!IsActiveAt(purchasedAt))
        {
            throw new DomainException("Only an active trial can be converted into a purchase.");
        }

        ConvertedAt = purchasedAt;
    }

    // A converted trial stays converted after it would have expired.
    public TrialPhase StatusAt(DateTime moment)
    {
        if (ConvertedAt is not null)
        {
            return TrialPhase.Converted;
        }

        return moment < ExpiresAt ? TrialPhase.Active : TrialPhase.Expired;
    }
}
