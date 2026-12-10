using Shared.Domain.Exceptions;

namespace Payment.Domain.Products;

// For a tour, one part is one key point.
public sealed record TrialOffer
{
    private const int MinimumFreeParts = 1;
    private const int MaximumFreeParts = 3;

    public int FreeParts { get; private init; }

    private TrialOffer() { }

    public TrialOffer(int freeParts)
    {
        if (freeParts < MinimumFreeParts || freeParts > MaximumFreeParts)
        {
            throw new DomainException($"A trial offers from {MinimumFreeParts} to {MaximumFreeParts} free parts.");
        }

        FreeParts = freeParts;
    }
}
