using Payment.Application.Products;
using Payment.Application.ShoppingCart;
using Payment.Application.SubscriptionPayouts;
using Payment.Application.Subscriptions;
using Payment.Application.Wallets;
using Payment.Domain.SubscriptionPayouts;
using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;

using Shared.Domain.Exceptions;

namespace Payment.Application.SubscriptionSettlement;

// Called only by the daily job, never by a user.
public sealed class SubscriptionSettlementService
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly ISubscriptionPricesRepository _prices;
    private readonly IWalletRepository _wallets;
    private readonly ISubscriptionPayoutRepository _payouts;
    private readonly IProductRepository _products;
    private readonly ITourPurchaseTokenRepository _purchases;
    private readonly IReachedTours _reachedTours;
    private readonly SubscriptionRenewal _renewal;
    private readonly EpicPayoutCalculation _payoutCalculation;
    private readonly IUnitOfWork _unitOfWork;

    public SubscriptionSettlementService(
        ISubscriptionRepository subscriptions,
        ISubscriptionPricesRepository prices,
        IWalletRepository wallets,
        ISubscriptionPayoutRepository payouts,
        IProductRepository products,
        ITourPurchaseTokenRepository purchases,
        IReachedTours reachedTours,
        SubscriptionRenewal renewal,
        EpicPayoutCalculation payoutCalculation,
        IUnitOfWork unitOfWork)
    {
        _subscriptions = subscriptions;
        _prices = prices;
        _wallets = wallets;
        _payouts = payouts;
        _products = products;
        _purchases = purchases;
        _reachedTours = reachedTours;
        _renewal = renewal;
        _payoutCalculation = payoutCalculation;
        _unitOfWork = unitOfWork;
    }

    // The daily job settles the subscriptions one by one, each with its own save, so one that fails
    // does not hold back the payouts and renewals of the others.
    public Task<List<Guid>> GetSubscriptionsToSettleAsync()
    {
        return _subscriptions.GetIdsToSettleAsync(DateTime.UtcNow);
    }

    // The ended Epic periods are paid out first, then the subscription is renewed if it is due, and
    // both are saved together.
    public async Task SettleAsync(Guid subscriptionId)
    {
        var now = DateTime.UtcNow;
        var subscription = await _subscriptions.GetByIdAsync(subscriptionId)
            ?? throw new NotFoundException("The subscription does not exist.");
        var periods = subscription.EndedEpicPeriodsToPayOutAt(now);
        if (periods.Count > 0)
        {
            var ownedTourIds = (await _purchases.GetPurchasedTourIdsAsync(subscription.BuyerId)).ToHashSet();
            var authorWallets = new Dictionary<Guid, Wallet>();
            foreach (var period in periods)
            {
                var passedTourIds = await _reachedTours.GetToursWithReachedKeyPointsAsync(
                    subscription.BuyerId, period.Term.StartsAt, period.Term.EndsAt);
                var products = await _products.GetByTourIdsAsync(passedTourIds);
                var wallets = await GetWalletsAsync(products.Select(product => product.AuthorId).ToList(), authorWallets);

                _payouts.Add(_payoutCalculation.PayOut(
                    subscription, period.Id, passedTourIds, products, ownedTourIds, wallets, now));
            }
        }

        if (subscription.IsDueAt(now))
        {
            var wallet = await _wallets.GetByUserIdAsync(subscription.BuyerId)
                ?? throw new NotFoundException("The subscriber's wallet does not exist.");
            _renewal.Renew(subscription, wallet, await _prices.GetAsync(), now);
        }

        await _unitOfWork.SaveChangesAsync();
    }

    // An author without a wallet gets one, once per subscription, so two payouts to the same author share it.
    private async Task<List<Wallet>> GetWalletsAsync(List<Guid> authorIds, Dictionary<Guid, Wallet> known)
    {
        var missing = authorIds.Distinct().Where(authorId => !known.ContainsKey(authorId)).ToList();
        foreach (var wallet in await _wallets.GetByUserIdsAsync(missing))
        {
            known[wallet.UserId] = wallet;
        }

        foreach (var authorId in missing.Where(authorId => !known.ContainsKey(authorId)))
        {
            var wallet = new Wallet(authorId);
            _wallets.Add(wallet);
            known[authorId] = wallet;
        }

        return authorIds.Distinct().Select(authorId => known[authorId]).ToList();
    }
}
