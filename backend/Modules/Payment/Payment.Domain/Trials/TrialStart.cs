using Payment.Domain.Products;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Trials;

// Starting a trial needs the product, the buyer's purchase and the buyer's earlier trial,
// so the rules live here rather than in a single aggregate.
public sealed class TrialStart
{
    public Trial Start(
        Guid buyerId, Product product, bool tourAvailable, bool ownsTour, Trial? existingTrial, DateTime now)
    {
        if (buyerId == product.AuthorId)
        {
            throw new DomainException("The author cannot try their own tour.");
        }
        if (ownsTour)
        {
            throw new DomainException("You already own this tour.");
        }
        if (existingTrial is not null)
        {
            throw new DomainException("You have already tried this tour.");
        }
        if (product.TrialOffer is null || !tourAvailable)
        {
            throw new DomainException("This tour offers no trial.");
        }

        return new Trial(buyerId, product.TourId, product.TrialOffer.FreeParts, now);
    }
}
