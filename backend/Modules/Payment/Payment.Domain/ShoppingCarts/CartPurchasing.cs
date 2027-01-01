using Payment.Domain.BundlePurchases;
using Payment.Domain.Coupons;
using Payment.Domain.GiftCards;
using Payment.Domain.PartnerSales;
using Payment.Domain.Products;
using Payment.Domain.Sales;
using Payment.Domain.TourPurchases;
using Payment.Domain.Trials;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Domain.ShoppingCarts;

public sealed class CartPurchasing
{
    private readonly CartPricing _pricing;

    public CartPurchasing(CartPricing pricing)
    {
        _pricing = pricing;
    }

    public void AddToCart(
        ShoppingCart cart, Product product, CartContents contents, IReadOnlySet<Guid> availableTours,
        IReadOnlySet<Guid> purchasedBundleIds, PartnerReferral? partnerReferral = null)
    {
        EnsureAvailable(new OrderItem(product, 0), contents, availableTours, purchasedBundleIds);
        cart.AddItem(product, contents, partnerReferral);
    }

    // Accept a valid coupon even if it loses to another coupon on the same product.
    public void EnterCoupon(
        ShoppingCart cart, Coupon coupon, IReadOnlySet<Guid> usedCouponIds, DateOnly today, CartContents? contents = null)
    {
        if (coupon.IsExpiredOn(today))
        {
            throw new DomainException("The coupon has expired.");
        }

        if (usedCouponIds.Contains(coupon.Id))
        {
            throw new DomainException("You have already used this coupon.");
        }

        if (CouponAllocation.FindTargetItem(cart, coupon, CartPricing.PricesFor(cart, contents)) is null)
        {
            throw new DomainException("The cart has no product this coupon applies to.");
        }

        cart.EnterCoupon(coupon.Id);
    }

    public void EnterGiftCard(ShoppingCart cart, GiftCard giftCard, DateTime moment)
    {
        if (!giftCard.CanBeUsedBy(cart.UserId, moment))
        {
            throw new DomainException("The gift card is not yours or is no longer valid.");
        }

        cart.EnterGiftCard(giftCard.Id);
    }

    public CartPurchase Checkout(
        ShoppingCart cart,
        Wallet wallet,
        IReadOnlyCollection<Coupon> coupons,
        GiftCard? giftCard,
        BuyerHistory history,
        CartContents contents,
        IReadOnlyCollection<Trial> trials,
        IReadOnlySet<Guid> availableTourIds,
        long seenTotalInEc,
        CartConfirmation? confirmation,
        DateTime purchasedAt,
        int subscriptionDiscountPercent = 0)
    {
        ValidateCheckout(cart, wallet, history, contents, availableTourIds);
        var price = _pricing.Price(
            cart, coupons, history.UsedCouponIds, giftCard, purchasedAt, contents, subscriptionDiscountPercent);
        if (price.TotalFromWalletInEc != seenTotalInEc || confirmation is null
            || !price.Confirmation(cart, contents).Matches(confirmation))
        {
            throw new DomainException("The cart total has changed. Review the cart and confirm the purchase again.");
        }

        var tokens = new List<TourPurchaseToken>();
        var bundles = new List<BundlePurchase>();
        var referredTours = new List<ReferredTourPurchase>();
        var charges = new List<PurchaseCharge>();
        var paidItems = new List<(OrderItem Item, int PaidInEc)>();
        foreach (var item in cart.Items)
        {
            var allocation = price.Coupons.AppliedTo(item.ProductId);
            var discount = allocation?.DiscountInEc ?? 0;
            var personalized = price.PersonalizedPrices[item.ProductId];
            var charge = new PurchaseCharge(
                item.TourId, item.BundleId, personalized, discount, price.GiftCardOn(item.ProductId),
                price.SubscriptionDiscountOn(item.ProductId));
            charges.Add(charge);
            paidItems.Add((item, charge.PaidInEc));
            if (item.BundleId is Guid bundleId)
            {
                bundles.Add(new BundlePurchase(cart.UserId, bundleId, charge.PaidInEc, purchasedAt, allocation?.CouponId));
                tokens.AddRange(contents.UnownedToursFor(item)
                    .Select(tour => new TourPurchaseToken(cart.UserId, tour.TourId, purchasedAt)));
            }
            else if (item.TourId is Guid tourId)
            {
                var token = new TourPurchaseToken(cart.UserId, tourId, purchasedAt, allocation?.CouponId, discount);
                tokens.Add(token);
                if (item.PartnerReferral is { } referral)
                {
                    referredTours.Add(new ReferredTourPurchase(
                        token, item.ProductId, item.AuthorId, referral, charge.PaidInEc));
                }
            }
        }

        wallet.ChargeForPurchases(charges, purchasedAt);
        if (price.GiftCard is { IsApplied: true })
        {
            giftCard!.Redeem(cart.UserId, purchasedAt);
        }

        var sales = paidItems.Where(paid => paid.PaidInEc > 0)
            .Select(paid => new Sale(paid.Item.ProductId, paid.Item.AuthorId, cart.UserId, paid.PaidInEc, purchasedAt))
            .ToList();
        ConvertActiveTrials(cart.UserId, tokens, trials, purchasedAt);
        cart.ClearAfterPurchase();
        return new CartPurchase(tokens, bundles, referredTours, sales);
    }

    // Sale P1: a partner's commission comes out of the author's share, so the buyer's payment is
    // shared among the author, the partner and the platform. The buyer was charged at checkout,
    // before the earnings are added, so an author buying their own tour cannot pay with the
    // earnings from the same purchase. A product paid 0 EC has no sale.
    public void PayEarnings(
        CartPurchase purchase, IReadOnlyCollection<PartnerSale> partnerSales, Wallet buyerWallet,
        IReadOnlyCollection<Wallet> authorWallets)
    {
        foreach (var sale in purchase.Sales)
        {
            if (partnerSales.SingleOrDefault(partnerSale => partnerSale.ProductId == sale.ProductId) is { } partnerSale)
            {
                sale.PayPartnerCommission(partnerSale);
            }

            var authorWallet = sale.AuthorId == buyerWallet.UserId
                ? buyerWallet
                : authorWallets.SingleOrDefault(candidate => candidate.UserId == sale.AuthorId)
                    ?? throw new DomainException("The author's wallet is missing.");
            authorWallet.ReceiveSaleEarnings(sale);
        }
    }

    // P1: the buyer's trial of a bought tour that is still active becomes converted.
    // P4: an expired trial stays expired, and a tour without a trial has nothing to convert.
    private static void ConvertActiveTrials(
        Guid buyerId, IReadOnlyCollection<TourPurchaseToken> tokens, IReadOnlyCollection<Trial> trials, DateTime purchasedAt)
    {
        var boughtTrials = trials.Where(trial =>
            trial.BuyerId == buyerId && tokens.Any(token => token.TourId == trial.TourId));
        foreach (var trial in boughtTrials.Where(trial => trial.IsActiveAt(purchasedAt)))
        {
            trial.Convert(purchasedAt);
        }
    }

    private static void ValidateCheckout(
        ShoppingCart cart,
        Wallet wallet,
        BuyerHistory history,
        CartContents contents,
        IReadOnlySet<Guid> availableTourIds)
    {
        if (cart.Items.Count == 0)
        {
            throw new DomainException("The cart is empty.");
        }

        if (cart.UserId != wallet.UserId)
        {
            throw new DomainException("The cart and wallet must belong to the same buyer.");
        }

        foreach (var item in cart.Items)
        {
            EnsureAvailable(item, contents, availableTourIds, history.PurchasedBundleIds);
        }

        cart.EnsureNoOverlappingTours(contents);
    }

    private static void EnsureAvailable(
        OrderItem item, CartContents contents, IReadOnlySet<Guid> availableTours, IReadOnlySet<Guid> purchasedBundleIds)
    {
        if (item.BundleId is Guid bundleId)
        {
            if (purchasedBundleIds.Contains(bundleId))
            {
                throw new DomainException("You already own this bundle.");
            }

            var tours = contents.ToursFor(item);
            if (!contents.IsBundleOnOffer(bundleId) || tours.Count == 0 || tours.Any(tour => !availableTours.Contains(tour.TourId)))
            {
                throw new DomainException($"The bundle '{item.Name}' is no longer available.");
            }
        }
        else if (item.TourId is Guid tourId)
        {
            if (!availableTours.Contains(tourId))
            {
                throw new DomainException($"The tour '{item.Name}' is no longer available.");
            }

            if (contents.OwnsTour(tourId))
            {
                throw new DomainException("You already own this tour.");
            }
        }
        else
        {
            throw new DomainException($"The product '{item.Name}' is no longer available.");
        }
    }
}
