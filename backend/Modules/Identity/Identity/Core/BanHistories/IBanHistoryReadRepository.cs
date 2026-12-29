using Identity.Core.AccountBanning;
using Shared.Domain;

namespace Identity.Core.BanHistories;

public interface IBanHistoryReadRepository
{
    Task<PageResult<AccountSummaryDto>> SearchAccountsAsync(string text, DateTime moment, int page, int pageSize);
    Task<AccountDetailsDto?> GetAccountAsync(Guid userId, DateTime moment);
}
