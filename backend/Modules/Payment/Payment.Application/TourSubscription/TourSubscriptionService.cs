using Identity.Contracts;
using Payment.Application.Subscriptions;
using Payment.Application.Wallets;
using Payment.Domain.Subscriptions;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Application.TourSubscription;

public sealed class TourSubscriptionService
{
    private readonly ISubscriptionRepository _subscriptions;
    private readonly ISubscriptionPricesRepository _prices;
    private readonly IWalletRepository _wallets;
    private readonly SubscriptionPurchase _purchase;
    private readonly IIdentityApi _identityApi;
    private readonly IUnitOfWork _unitOfWork;

    public TourSubscriptionService(
        ISubscriptionRepository subscriptions,
        ISubscriptionPricesRepository prices,
        IWalletRepository wallets,
        SubscriptionPurchase purchase,
        IIdentityApi identityApi,
        IUnitOfWork unitOfWork)
    {
        _subscriptions = subscriptions;
        _prices = prices;
        _wallets = wallets;
        _purchase = purchase;
        _identityApi = identityApi;
        _unitOfWork = unitOfWork;
    }

    // A buyer without a wallet has 0 EC, so the payment is refused like any other without enough EC.
    public async Task SubscribeAsync(Guid buyerId, SubscribeDto dto)
    {
        if (!await _identityApi.IsEmailConfirmedAsync(buyerId))
        {
            throw new DomainException("Confirm your email address before you subscribe.");
        }

        var existing = await _subscriptions.GetByBuyerIdAsync(buyerId);
        var subscription = existing ?? new Subscription(buyerId);
        var wallet = await _wallets.GetByUserIdAsync(buyerId) ?? new Wallet(buyerId);
        var prices = await _prices.GetAsync();

        _purchase.Subscribe(subscription, wallet, prices, dto.Tier, dto.SeenPriceInEc, DateTime.UtcNow);
        if (existing is null)
        {
            _subscriptions.Add(subscription);
        }

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CancelAsync(Guid buyerId)
    {
        var subscription = await GetAsync(buyerId);
        subscription.Cancel(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ResumeAsync(Guid buyerId)
    {
        var subscription = await GetAsync(buyerId);
        subscription.Resume(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ChooseNextTierAsync(Guid buyerId, NextTierDto dto)
    {
        var subscription = await GetAsync(buyerId);
        subscription.ChooseNextTier(dto.Tier, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Subscription> GetAsync(Guid buyerId)
    {
        return await _subscriptions.GetByBuyerIdAsync(buyerId)
            ?? throw new DomainException("You have no subscription.");
    }
}
