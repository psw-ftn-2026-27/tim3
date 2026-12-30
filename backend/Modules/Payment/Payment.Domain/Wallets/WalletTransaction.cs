using Payment.Domain.PartnerSales;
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
    }

    internal WalletTransaction(PartnerSale sale) : base(Guid.NewGuid())
    {
        Kind = WalletTransactionKind.PartnerCommission;
        Amount = sale.CommissionInEc;
        OccurredAt = sale.PurchasedAt;
        PartnerSaleId = sale.Id;
        TourId = sale.TourId;
    }
}
