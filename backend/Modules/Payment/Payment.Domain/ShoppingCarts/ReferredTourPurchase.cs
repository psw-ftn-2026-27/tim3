using Payment.Domain.TourPurchases;

namespace Payment.Domain.ShoppingCarts;

public sealed record ReferredTourPurchase(
    TourPurchaseToken Token, Guid ProductId, Guid AuthorId, PartnerReferral Referral, int FinalPriceInEc);
