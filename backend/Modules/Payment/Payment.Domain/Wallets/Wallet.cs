using Payment.Domain.PartnerSales;
using Payment.Domain.Sales;
using Payment.Domain.SubscriptionPayouts;
using Payment.Domain.Subscriptions;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Wallets;

public sealed class Wallet : AggregateRoot
{
    private readonly List<WalletTransaction> _transactions = [];

    public Guid UserId { get; private set; }
    public int Balance { get; private set; }
    public IReadOnlyCollection<WalletTransaction> Transactions => _transactions.AsReadOnly();

    private Wallet() { }

    public Wallet(Guid userId) : base(Guid.NewGuid())
    {
        if (userId == Guid.Empty)
        {
            throw new DomainException("A wallet must have an owner.");
        }

        UserId = userId;
        Balance = 0;
    }

    public void Deposit(int amount, Guid administratorId, DateTime occurredAt)
    {
        if (amount <= 0)
        {
            throw new DomainException("The deposit amount must be positive.");
        }

        if (amount > int.MaxValue - Balance)
        {
            throw new DomainException("The deposit exceeds the maximum wallet balance.");
        }

        _transactions.Add(new WalletTransaction(WalletTransactionKind.Deposit, amount, administratorId, occurredAt));
        Balance += amount;
    }

    public void ReverseDeposit(Guid depositId, Guid administratorId, DateTime occurredAt)
    {
        var deposit = _transactions.SingleOrDefault(transaction =>
            transaction.Id == depositId && transaction.Kind == WalletTransactionKind.Deposit)
            ?? throw new NotFoundException("The deposit does not exist in this wallet.");

        var elapsed = occurredAt - deposit.OccurredAt;
        if (elapsed < TimeSpan.Zero || elapsed > TimeSpan.FromHours(24))
        {
            throw new DomainException("The deposit can only be reversed within 24 hours.");
        }

        if (_transactions.Any(transaction => transaction.OriginalDepositId == depositId))
        {
            throw new DomainException("The deposit has already been reversed.");
        }

        if (Balance < deposit.Amount)
        {
            throw new DomainException("The wallet has insufficient EC to reverse the deposit.");
        }

        _transactions.Add(new WalletTransaction(
            WalletTransactionKind.Reversal, -deposit.Amount, administratorId, occurredAt, deposit.Id));
        Balance -= deposit.Amount;
    }

    // P6: only the part not paid by a gift card is taken from the wallet, so a fully covered purchase needs no EC.
    internal void ChargeForPurchases(IReadOnlyCollection<PurchaseCharge> charges, DateTime occurredAt)
    {
        var total = charges.Sum(charge => (long)charge.FromWalletInEc);
        if (Balance < total)
        {
            throw new DomainException($"The wallet has insufficient EC for this purchase. Available: {Balance} EC; required: {total} EC.");
        }

        foreach (var charge in charges)
        {
            _transactions.Add(new WalletTransaction(charge, occurredAt));
        }

        Balance -= (int)total;
    }

    // Earnings of 0 EC change no balance, so they leave no transaction.
    internal void ReceiveSaleEarnings(Sale sale)
    {
        if (sale.AuthorId != UserId)
        {
            throw new DomainException("Sale earnings belong to the author's wallet.");
        }

        if (sale.Split.AuthorShareInEc == 0)
        {
            return;
        }

        if (sale.Split.AuthorShareInEc > int.MaxValue - Balance)
        {
            throw new DomainException("The earnings exceed the maximum wallet balance.");
        }

        _transactions.Add(new WalletTransaction(sale));
        Balance += sale.Split.AuthorShareInEc;
    }

    // A share of 0 EC adds no row, like a sale with no earnings.
    internal void ReceiveSubscriptionEarnings(SubscriptionPayout payout, PayoutShare share)
    {
        if (share.AuthorId != UserId)
        {
            throw new DomainException("Subscription earnings belong to the author's wallet.");
        }

        if (share.AmountInEc == 0)
        {
            return;
        }

        if (share.AmountInEc > int.MaxValue - Balance)
        {
            throw new DomainException("The earnings exceed the maximum wallet balance.");
        }

        _transactions.Add(new WalletTransaction(payout, share));
        Balance += share.AmountInEc;
    }

    public bool HasAtLeast(int amount) => Balance >= amount;

    // Subscription P3
    internal void PayForSubscription(SubscriptionTier tier, int amount, DateTime occurredAt)
    {
        if (!HasAtLeast(amount))
        {
            throw new DomainException($"The wallet has insufficient EC for the subscription. Available: {Balance} EC; required: {amount} EC.");
        }

        _transactions.Add(new WalletTransaction(tier, amount, occurredAt));
        Balance -= amount;
    }

    public void PayForGiftCard(int amount, DateTime occurredAt)
    {
        if (Balance < amount)
        {
            throw new DomainException("The wallet has insufficient EC to pay for the gift card.");
        }

        _transactions.Add(new WalletTransaction(WalletTransactionKind.GiftCardPurchase, -amount, null, occurredAt));
        Balance -= amount;
    }

    public void CreditPartnerCommission(PartnerSale sale)
    {
        if (sale.PartnerId != UserId)
        {
            throw new DomainException("The wallet can only receive its owner's partner commission.");
        }

        if (sale.CommissionInEc == 0)
        {
            return;
        }

        if (sale.CommissionInEc > int.MaxValue - Balance)
        {
            throw new DomainException("The partner commission exceeds the maximum wallet balance.");
        }

        _transactions.Add(new WalletTransaction(sale));
        Balance += sale.CommissionInEc;
    }
}
