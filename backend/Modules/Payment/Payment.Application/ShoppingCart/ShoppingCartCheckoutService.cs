using Identity.Contracts;
using Payment.Application.BundlePurchases;
using Payment.Application.Coupons;
using Payment.Application.GiftCards;
using Payment.Application.PartnerCampaigns;
using Payment.Application.PartnerCollections;
using Payment.Application.PartnerSales;
using Payment.Application.Products;
using Payment.Application.Sales;
using Payment.Application.Subscriptions;
using Payment.Application.Trials;
using Payment.Application.Wallets;
using Payment.Domain.PartnerSales;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Application.ShoppingCart;

public sealed class ShoppingCartCheckoutService
{
    private readonly IShoppingCartRepository _carts;
    private readonly IWalletRepository _wallets;
    private readonly ICouponRepository _coupons;
    private readonly IGiftCardRepository _giftCards;
    private readonly ITourPurchaseTokenRepository _tokens;
    private readonly IBundlePurchaseRepository _purchases;
    private readonly ISaleRepository _sales;
    private readonly ISubscriptionRepository _subscriptions;
    private readonly ITrialRepository _trials;
    private readonly ITourAvailability _availability;
    private readonly CartContentsReader _contents;
    private readonly CartPurchasing _purchasing;
    private readonly IIdentityApi _identityApi;
    private readonly IPartnerCampaignRepository _campaigns;
    private readonly IPartnerCollectionRepository _collections;
    private readonly IPartnerSaleRepository _partnerSales;
    private readonly PartnerSaleEligibility _partnerSaleEligibility;
    private readonly IUnitOfWork _unitOfWork;

    public ShoppingCartCheckoutService(
        IShoppingCartRepository carts,
        IWalletRepository wallets,
        ICouponRepository coupons,
        IGiftCardRepository giftCards,
        ITourPurchaseTokenRepository tokens,
        IBundlePurchaseRepository purchases,
        ISaleRepository sales,
        ISubscriptionRepository subscriptions,
        ITrialRepository trials,
        ITourAvailability availability,
        CartContentsReader contents,
        CartPurchasing purchasing,
        IIdentityApi identityApi,
        IPartnerCampaignRepository campaigns,
        IPartnerCollectionRepository collections,
        IPartnerSaleRepository partnerSales,
        PartnerSaleEligibility partnerSaleEligibility,
        IUnitOfWork unitOfWork)
    {
        _carts = carts;
        _wallets = wallets;
        _coupons = coupons;
        _giftCards = giftCards;
        _tokens = tokens;
        _purchases = purchases;
        _sales = sales;
        _subscriptions = subscriptions;
        _trials = trials;
        _availability = availability;
        _contents = contents;
        _purchasing = purchasing;
        _identityApi = identityApi;
        _campaigns = campaigns;
        _collections = collections;
        _partnerSales = partnerSales;
        _partnerSaleEligibility = partnerSaleEligibility;
        _unitOfWork = unitOfWork;
    }

    public async Task CheckoutAsync(Guid userId, CheckoutDto dto)
    {
        if (!await _identityApi.IsEmailConfirmedAsync(userId))
        {
            throw new DomainException("Confirm your email address before you buy.");
        }

        var cart = await _carts.GetByUserIdAsync(userId)
            ?? throw new DomainException("The cart is empty.");
        var contents = await _contents.ReadAsync(userId, cart.Items.Select(item => item.BundleId));
        var tourIds = cart.Items.SelectMany(contents.ToursFor).Select(tour => tour.TourId).Distinct().ToList();
        var available = await _availability.GetAvailableTourIdsAsync(tourIds);
        var history = await _contents.ReadHistoryAsync(userId);
        var coupons = await _coupons.GetByIdsAsync(cart.CouponIds);
        var giftCard = cart.GiftCardId is null ? null : await _giftCards.GetByIdAsync(cart.GiftCardId.Value);
        var trials = await _trials.GetByBuyerAsync(userId, tourIds);
        var existingWallet = await _wallets.GetByUserIdAsync(userId);
        var wallet = existingWallet ?? new Wallet(userId);
        var authorIds = cart.Items.Select(item => item.AuthorId).Where(authorId => authorId != userId).Distinct().ToList();
        var existingAuthorWallets = await _wallets.GetByUserIdsAsync(authorIds);
        var newAuthorWallets = authorIds
            .Where(authorId => existingAuthorWallets.All(authorWallet => authorWallet.UserId != authorId))
            .Select(authorId => new Wallet(authorId))
            .ToList();

        List<Wallet> authorWallets = [.. existingAuthorWallets, .. newAuthorWallets];
        var subscription = await _subscriptions.GetByBuyerIdAsync(userId);
        var now = DateTime.UtcNow;

        var purchase = _purchasing.Checkout(
            cart, wallet, coupons, giftCard, history, contents, trials, available, dto.SeenTotalInEc,
            ToConfirmation(dto.Confirmation), now, subscription?.CartDiscountPercentAt(now) ?? 0);
        if (existingWallet is null)
        {
            _wallets.Add(wallet);
        }

        foreach (var authorWallet in newAuthorWallets)
        {
            _wallets.Add(authorWallet);
        }

        foreach (var token in purchase.Tokens)
        {
            _tokens.Add(token);
        }

        foreach (var bundle in purchase.Bundles)
        {
            _purchases.Add(bundle);
        }

        var partnerSales = await RecordPartnerSalesAsync(purchase.ReferredTours, [wallet, .. authorWallets]);
        _purchasing.PayEarnings(purchase, partnerSales, wallet, authorWallets);
        foreach (var sale in purchase.Sales)
        {
            _sales.Add(sale);
        }

        await _unitOfWork.SaveChangesAsync();
    }

    // A partner who is also the buyer or an author of the purchase uses the wallet already loaded.
    private async Task<List<PartnerSale>> RecordPartnerSalesAsync(
        IReadOnlyList<ReferredTourPurchase> purchases, IReadOnlyCollection<Wallet> knownWallets)
    {
        var partnerSales = new List<PartnerSale>();
        var partnerWallets = knownWallets.ToDictionary(wallet => wallet.UserId);
        foreach (var purchase in purchases)
        {
            var referral = purchase.Referral;
            var campaign = await _campaigns.GetByIdAsync(referral.CampaignId, purchase.AuthorId);
            var collection = await _collections.GetByIdAsync(referral.CollectionId, referral.PartnerId);
            var sale = _partnerSaleEligibility.Record(purchase, collection, campaign);
            if (sale is null)
            {
                continue;
            }

            _partnerSales.Add(sale);
            partnerSales.Add(sale);
            if (sale.CommissionInEc == 0)
            {
                continue;
            }

            if (!partnerWallets.TryGetValue(sale.PartnerId, out var wallet))
            {
                wallet = await _wallets.GetByUserIdAsync(sale.PartnerId);
                if (wallet is null)
                {
                    wallet = new Wallet(sale.PartnerId);
                    _wallets.Add(wallet);
                }

                partnerWallets.Add(sale.PartnerId, wallet);
            }

            wallet.CreditPartnerCommission(sale);
        }

        return partnerSales;
    }

    private static CartConfirmation? ToConfirmation(CartConfirmationDto? dto)
    {
        if (dto?.Items is null || dto.Items.Any(item => item?.TourIdsToAcquire is null))
        {
            return null;
        }

        return new CartConfirmation(dto.AppliedGiftCardId, dto.UnusedGiftCardInEc, dto.Items.Select(item =>
            new CartConfirmationLine(item.ProductId, item.PriceInEc, item.OwnershipDiscountInEc, item.CouponId,
                item.CouponDiscountInEc, item.SubscriptionDiscountInEc, item.GiftCardInEc, item.TourIdsToAcquire)).ToArray());
    }
}
