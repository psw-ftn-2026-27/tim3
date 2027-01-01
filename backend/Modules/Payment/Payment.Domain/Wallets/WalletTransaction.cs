using Payment.Domain.PartnerSales;
using Payment.Domain.Sales;
using Payment.Domain.SubscriptionPayouts;
using Payment.Domain.Subscriptions;
using Shared.Domain;

namespace Payment.Domain.Wallets;

public sealed class WalletTransaction : Entity
{
    public int Amount { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public WalletTransactionKind Kind { get; private set; }
    public Guid? AdministratorId { get; private set; }
    public Guid? OriginalDepositId { get; private set; }
    public Guid? TourId { get; private set; }
    public Guid? BundleId { get; private set; }
    public Guid? PartnerSaleId { get; private set; }
    public int DiscountInEc { get; private set; }
    public int GiftCardInEc { get; private set; }
    public Guid? SaleId { get; private set; }
    // Only for subscription earnings; TourId then names the tour that earned them.
    public Guid? PayoutId { get; private set; }
    public int SubscriptionDiscountInEc { get; private set; }
    // Only for a subscription payment. The tier, not the period, because the period belongs to another aggregate.
    public SubscriptionTier? SubscriptionTier { get; private set; }

    private WalletTransaction() { }

    internal WalletTransaction(
        WalletTransactionKind kind, int amount, Guid? administratorId, DateTime occurredAt, Guid? originalDepositId = null)
        : base(Guid.NewGuid())
    {
        Kind = kind;
        Amount = amount;
        AdministratorId = administratorId;
        OccurredAt = occurredAt;
        OriginalDepositId = originalDepositId;
    }

    internal WalletTransaction(PurchaseCharge charge, DateTime occurredAt) : base(Guid.NewGuid())
    {
        Amount = -charge.FromWalletInEc;
        OccurredAt = occurredAt;
        Kind = WalletTransactionKind.Purchase;
        AdministratorId = Guid.Empty;
        TourId = charge.TourId;
        BundleId = charge.BundleId;
        DiscountInEc = charge.DiscountInEc;
        GiftCardInEc = charge.GiftCardInEc;
        SubscriptionDiscountInEc = charge.SubscriptionDiscountInEc;
    }

    internal WalletTransaction(SubscriptionTier tier, int amount, DateTime occurredAt) : base(Guid.NewGuid())
    {
        Amount = -amount;
        OccurredAt = occurredAt;
        Kind = WalletTransactionKind.SubscriptionPayment;
        SubscriptionTier = tier;
    }

    internal WalletTransaction(PartnerSale sale) : base(Guid.NewGuid())
    {
        Kind = WalletTransactionKind.PartnerCommission;
        Amount = sale.CommissionInEc;
        OccurredAt = sale.PurchasedAt;
        PartnerSaleId = sale.Id;
        TourId = sale.TourId;
    }

    // The product's name and the paid amount are read from the sale, not copied here.
    internal WalletTransaction(Sale sale) : base(Guid.NewGuid())
    {
        Amount = sale.Split.AuthorShareInEc;
        OccurredAt = sale.SoldAt;
        Kind = WalletTransactionKind.SaleEarnings;
        SaleId = sale.Id;
    }

    internal WalletTransaction(SubscriptionPayout payout, PayoutShare share) : base(Guid.NewGuid())
    {
        Amount = share.AmountInEc;
        OccurredAt = payout.PaidOutAt;
        Kind = WalletTransactionKind.SubscriptionEarnings;
        PayoutId = payout.Id;
        TourId = share.TourId;
    }
}
