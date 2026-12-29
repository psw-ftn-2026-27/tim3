using Identity.Core.BanHistories;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Identity.Core.AccountBanning;

public sealed class AccountBanningQueries
{
    private readonly IBanHistoryReadRepository _banHistoryReadRepository;

    public AccountBanningQueries(IBanHistoryReadRepository banHistoryReadRepository)
    {
        _banHistoryReadRepository = banHistoryReadRepository;
    }

    public Task<PageResult<AccountSummaryDto>> SearchAccountsAsync(string text, int page, int pageSize)
    {
        return _banHistoryReadRepository.SearchAccountsAsync(
            text, DateTime.UtcNow, Math.Max(1, page), Math.Clamp(pageSize, 1, 100));
    }

    public async Task<AccountDetailsDto> GetAccountAsync(Guid userId)
    {
        return await _banHistoryReadRepository.GetAccountAsync(userId, DateTime.UtcNow)
            ?? throw new NotFoundException("This account does not exist.");
    }
}
