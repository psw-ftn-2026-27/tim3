using Microsoft.EntityFrameworkCore;
using Payment.Application.Wallets;
using Payment.Domain.Sales;
using Payment.Domain.SubscriptionPayouts;
using Payment.Domain.Wallets;
using Shared.Domain;

namespace Payment.Infrastructure.Persistence.Wallets;

internal sealed class WalletReadRepository : IWalletReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public WalletReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Dictionary<Guid, int>> GetBalancesByUserIdsAsync(List<Guid> userIds)
    {
        return _dbContext.Wallets
            .Where(wallet => userIds.Contains(wallet.UserId))
            .Select(wallet => new { wallet.UserId, wallet.Balance })
            .ToDictionaryAsync(wallet => wallet.UserId, wallet => wallet.Balance);
    }

    public async Task<WalletDto?> GetByUserIdAsync(Guid userId, int page, int pageSize)
    {
        var offset = (int)Math.Min((page - 1L) * pageSize, int.MaxValue);

        var wallet = await _dbContext.Wallets
            .Where(wallet => wallet.UserId == userId)
            .Select(wallet => new
            {
                wallet.Balance,
                Count = wallet.Transactions.Count,
                Transactions = wallet.Transactions
                    .OrderByDescending(transaction => transaction.OccurredAt)
                    .ThenBy(transaction => transaction.Id)
                    .Skip(offset)
                    .Take(pageSize)
                    .Select(transaction => new
                    {
                        transaction.SaleId,
                        transaction.PayoutId,
                        Row = new WalletTransactionDto(
                            transaction.Id,
                            transaction.Amount,
                            transaction.OccurredAt,
                            transaction.Kind,
                            transaction.TourId,
                            transaction.DiscountInEc,
                            transaction.GiftCardInEc,
                            transaction.BundleId,
                            transaction.Kind == WalletTransactionKind.Deposit &&
                            wallet.Transactions.Any(reversal =>
                                reversal.Kind == WalletTransactionKind.Reversal &&
                                reversal.OriginalDepositId == transaction.Id),
                            null,
                            null,
                            null,
                            null,
                            transaction.SubscriptionTier,
                            transaction.SubscriptionDiscountInEc)
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync();
        if (wallet is null)
        {
            return null;
        }

        var sales = await GetSoldProductsAsync(
            wallet.Transactions.Where(row => row.SaleId != null).Select(row => row.SaleId!.Value).ToList());
        var payouts = await GetPayoutsAsync(
            wallet.Transactions.Where(row => row.PayoutId != null).Select(row => row.PayoutId!.Value).ToList());
        var rows = wallet.Transactions
            .Select(row => row.SaleId is Guid saleId && sales.TryGetValue(saleId, out var sale)
                ? WithSale(row.Row, sale)
                : row.PayoutId is Guid payoutId && payouts.TryGetValue(payoutId, out var payout)
                    ? WithPayout(row.Row, payout)
                    : row.Row)
            .ToList();
        return new WalletDto(wallet.Balance, new PageResult<WalletTransactionDto>(rows, wallet.Count));
    }

    // The product of a bundle has an empty TourId, so its BundleId decides what was sold.
    private static WalletTransactionDto WithSale(WalletTransactionDto row, SoldProduct sale)
    {
        return row with
        {
            TourId = sale.BundleId is null ? sale.TourId : null,
            BundleId = sale.BundleId,
            ProductName = sale.Name,
            PaidInEc = sale.PaidInEc,
            AuthorSharePercent = RevenueSplit.AuthorSharePercent,
            PartnerCommissionInEc = sale.PartnerCommissionInEc
        };
    }

    private Task<Dictionary<Guid, SoldProduct>> GetSoldProductsAsync(List<Guid> saleIds)
    {
        return _dbContext.Sales
            .Where(sale => saleIds.Contains(sale.Id))
            .Join(_dbContext.Products, sale => sale.ProductId, product => product.Id, (sale, product) =>
                new SoldProduct(sale.Id, product.Name, product.TourId, product.BundleId, sale.Split.PaidInEc,
                    sale.Split.PartnerCommissionInEc))
            .ToDictionaryAsync(sale => sale.SaleId);
    }

    // The tour of subscription earnings is already on the row; the payout gives the period and the base.
    private static WalletTransactionDto WithPayout(WalletTransactionDto row, PaidOutPeriod payout)
    {
        return row with
        {
            ProductName = row.TourId is Guid tourId ? payout.TourNames.GetValueOrDefault(tourId) : null,
            PaidInEc = payout.PaidInEc,
            AuthorSharePercent = EpicPayoutCalculation.AuthorsSharePercent,
            PeriodStartsAt = payout.StartsAt,
            PeriodEndsAt = payout.EndsAt,
            PayoutTourCount = payout.TourCount
        };
    }

    private async Task<Dictionary<Guid, PaidOutPeriod>> GetPayoutsAsync(List<Guid> payoutIds)
    {
        var payouts = await _dbContext.SubscriptionPayouts
            .Where(payout => payoutIds.Contains(payout.Id))
            .Select(payout => new
            {
                payout.Id,
                payout.PeriodStartsAt,
                payout.PeriodEndsAt,
                payout.PaidInEc,
                TourIds = payout.Shares.Select(share => share.TourId).ToList()
            })
            .ToListAsync();
        var tourIds = payouts.SelectMany(payout => payout.TourIds).Distinct().ToList();
        var names = await _dbContext.Products
            .Where(product => product.BundleId == null && tourIds.Contains(product.TourId))
            .ToDictionaryAsync(product => product.TourId, product => product.Name);

        return payouts.ToDictionary(payout => payout.Id, payout => new PaidOutPeriod(
            payout.PeriodStartsAt, payout.PeriodEndsAt, payout.PaidInEc, payout.TourIds.Count, names));
    }

    private sealed record PaidOutPeriod(
        DateTime StartsAt, DateTime EndsAt, int PaidInEc, int TourCount, IReadOnlyDictionary<Guid, string> TourNames);

    private sealed record SoldProduct(Guid SaleId, string Name, Guid TourId, Guid? BundleId, int PaidInEc, int PartnerCommissionInEc);

    // A purchase takes a negative amount from the wallet, and the gift card covers the rest of the discounted price.
    public Task<Dictionary<DateOnly, int>> GetRevenueByDayAsync(DateOnly from, DateOnly to)
    {
        return _dbContext.Wallets
            .SelectMany(wallet => wallet.Transactions)
            .Where(transaction => transaction.Kind == WalletTransactionKind.Purchase
                && DateOnly.FromDateTime(transaction.OccurredAt) >= from
                && DateOnly.FromDateTime(transaction.OccurredAt) <= to)
            .GroupBy(transaction => DateOnly.FromDateTime(transaction.OccurredAt))
            .Select(day => new { Date = day.Key, Revenue = day.Sum(transaction => transaction.GiftCardInEc - transaction.Amount) })
            .ToDictionaryAsync(day => day.Date, day => day.Revenue);
    }

    // A bundle is charged as a whole, without a tour, so its transactions match no tour. The sum of many
    // purchases can be higher than an int, although every price fits in one.
    public Task<Dictionary<Guid, long>> GetRevenueByTourAsync(List<Guid> tourIds, DateOnly from, DateOnly to)
    {
        return _dbContext.Wallets
            .SelectMany(wallet => wallet.Transactions)
            .Where(transaction => transaction.Kind == WalletTransactionKind.Purchase
                && transaction.TourId != null
                && tourIds.Contains(transaction.TourId.Value)
                && DateOnly.FromDateTime(transaction.OccurredAt) >= from
                && DateOnly.FromDateTime(transaction.OccurredAt) <= to)
            .GroupBy(transaction => transaction.TourId!.Value)
            .Select(tour => new { TourId = tour.Key, Revenue = tour.Sum(transaction => (long)transaction.GiftCardInEc - transaction.Amount) })
            .ToDictionaryAsync(tour => tour.TourId, tour => tour.Revenue);
    }
}
