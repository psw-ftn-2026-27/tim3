namespace Payment.Domain.Wallets;

public enum WalletTransactionKind
{
    Deposit,
    Reversal,
    Purchase,
    GiftCardPurchase,
    PartnerCommission,
    SaleEarnings,
    SubscriptionPayment,
    SubscriptionEarnings
}
