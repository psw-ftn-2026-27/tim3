using Identity.Core;
using Identity.Core.AccountBanning;
using Identity.Core.BanHistories;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Identity.Infrastructure.BanHistories;

internal sealed class BanHistoryReadRepository : IBanHistoryReadRepository
{
    private const string AdministratorRole = "administrator";

    private readonly IdentityModuleDbContext _dbContext;

    public BanHistoryReadRepository(IdentityModuleDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Only the display name (the part of the address before the @) is matched and shown.
    public async Task<PageResult<AccountSummaryDto>> SearchAccountsAsync(
        string text, DateTime moment, int page, int pageSize)
    {
        var normalizedText = text.Trim().ToUpperInvariant();
        var matching = _dbContext.Users
            .Where(user => user.NormalizedUserName!
                .Substring(0, user.NormalizedUserName.IndexOf("@"))
                .Contains(normalizedText));

        var totalCount = await matching.CountAsync();
        var offset = (int)Math.Min((page - 1L) * pageSize, int.MaxValue);
        var users = await matching
            .OrderBy(user => user.NormalizedUserName)
            .Skip(offset)
            .Take(pageSize)
            .Select(user => new { user.Id, user.UserName })
            .ToListAsync();

        var endsOfBans = await GetEndsOfActiveBansAsync(users.Select(user => user.Id).ToList(), moment);
        var items = users.Select(user => new AccountSummaryDto(
            user.Id,
            DisplayName.From(user.UserName!),
            endsOfBans.ContainsKey(user.Id),
            endsOfBans.GetValueOrDefault(user.Id))).ToList();
        return new PageResult<AccountSummaryDto>(items, totalCount);
    }

    public async Task<AccountDetailsDto?> GetAccountAsync(Guid userId, DateTime moment)
    {
        var user = await _dbContext.Users
            .Where(user => user.Id == userId)
            .Select(user => new
            {
                user.UserName,
                IsAdministrator = _dbContext.UserRoles.Any(userRole => userRole.UserId == user.Id &&
                    _dbContext.Roles.Any(role => role.Id == userRole.RoleId && role.Name == AdministratorRole))
            })
            .SingleOrDefaultAsync();
        if (user is null)
        {
            return null;
        }

        var endsOfBans = await GetEndsOfActiveBansAsync([userId], moment);
        return new AccountDetailsDto(
            userId,
            DisplayName.From(user.UserName!),
            user.IsAdministrator,
            endsOfBans.ContainsKey(userId),
            endsOfBans.GetValueOrDefault(userId),
            await GetBansAsync(userId));
    }

    // Has an entry only for a banned user; its value is empty for a permanent ban.
    // The condition is the one in Ban.IsActiveAt, which SQL cannot call.
    private Task<Dictionary<Guid, DateTime?>> GetEndsOfActiveBansAsync(List<Guid> userIds, DateTime moment)
    {
        return _dbContext.BanHistories
            .Where(history => userIds.Contains(history.UserId))
            .SelectMany(history => history.Bans, (history, ban) => new { history.UserId, ban.LiftedAt, ban.BannedUntil })
            .Where(ban => ban.LiftedAt == null && (ban.BannedUntil == null || moment < ban.BannedUntil))
            .ToDictionaryAsync(ban => ban.UserId, ban => ban.BannedUntil);
    }

    private async Task<List<BanDto>> GetBansAsync(Guid userId)
    {
        var bans = await _dbContext.BanHistories
            .Where(history => history.UserId == userId)
            .SelectMany(history => history.Bans)
            .OrderByDescending(ban => ban.BannedAt)
            .Select(ban => new
            {
                ban.Id,
                ban.Duration,
                ban.Reason,
                BannedBy = _dbContext.Users.Where(user => user.Id == ban.BannedBy).Select(user => user.UserName).Single(),
                ban.BannedAt,
                ban.BannedUntil,
                LiftedBy = _dbContext.Users.Where(user => user.Id == ban.LiftedBy).Select(user => user.UserName).SingleOrDefault(),
                ban.LiftedAt
            })
            .ToListAsync();

        return bans.Select(ban => new BanDto(
            ban.Id,
            ban.Duration,
            ban.Reason,
            DisplayName.From(ban.BannedBy!),
            ban.BannedAt,
            ban.BannedUntil,
            ban.LiftedBy is null ? null : DisplayName.From(ban.LiftedBy),
            ban.LiftedAt)).ToList();
    }
}
