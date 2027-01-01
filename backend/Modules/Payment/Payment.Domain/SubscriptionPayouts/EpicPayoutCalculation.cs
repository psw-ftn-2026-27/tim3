using Payment.Domain.Products;
using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Domain.SubscriptionPayouts;

// Shares out one ended Epic period among the tours its subscriber walked, marks the period as paid
// out and pays each author. It needs the subscription, the products, what the buyer owns and the
// authors' wallets, so it is a domain service.
public sealed class EpicPayoutCalculation
{
    // P2: the authors share half of an Epic month, so the platform keeps more from Epic than from Rare.
    public const int AuthorsSharePercent = 50;

    // passedTourIds are the tours in which the buyer reached a key point during the period; the
    // products are those of these tours, and ownedTourIds what the buyer owns now.
    public SubscriptionPayout PayOut(
        Subscription subscription,
        Guid periodId,
        IReadOnlyCollection<Guid> passedTourIds,
        IReadOnlyCollection<Product> tourProducts,
        IReadOnlySet<Guid> ownedTourIds,
        IReadOnlyCollection<Wallet> authorWallets,
        DateTime moment)
    {
        var period = subscription.MarkPaidOut(periodId, moment);

        // P4, P5: each walked tour once, only one that Epic opened: not owned, not the buyer's own, not free.
        var tours = tourProducts
            .Where(product => product.BundleId is null && passedTourIds.Contains(product.TourId))
            .Where(product => !ownedTourIds.Contains(product.TourId))
            .Where(product => product.AuthorId != subscription.BuyerId && product.PriceInEc > 0)
            .DistinctBy(product => product.TourId)
            .ToList();

        // P2, P3: the authors' part of the payment, split equally per tour and rounded down.
        var authorsPart = (int)((long)period.PaidInEc * AuthorsSharePercent / 100);
        var shares = tours
            .Select(product => new PayoutShare(product.TourId, product.AuthorId, authorsPart / tours.Count))
            .ToList();

        var payout = new SubscriptionPayout(
            subscription.Id, subscription.BuyerId, period.Term, period.PaidInEc, shares, moment);
        foreach (var share in shares)
        {
            var wallet = authorWallets.SingleOrDefault(wallet => wallet.UserId == share.AuthorId)
                ?? throw new DomainException("The author's wallet is missing.");
            wallet.ReceiveSubscriptionEarnings(payout, share);
        }

        return payout;
    }
}
