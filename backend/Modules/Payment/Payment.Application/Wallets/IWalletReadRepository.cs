namespace Payment.Application.Wallets;

public interface IWalletReadRepository
{
    Task<Dictionary<Guid, int>> GetBalancesByUserIdsAsync(List<Guid> userIds);
    Task<WalletDto?> GetByUserIdAsync(Guid userId, int page, int pageSize);
    Task<Dictionary<DateOnly, int>> GetRevenueByDayAsync(DateOnly from, DateOnly to);

    // Only tours bought on their own. Tours without such a purchase are omitted.
    Task<Dictionary<Guid, long>> GetRevenueByTourAsync(List<Guid> tourIds, DateOnly from, DateOnly to);
}
