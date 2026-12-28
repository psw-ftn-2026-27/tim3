using Identity.Contracts;
using Identity.Core;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure;

internal sealed class IdentityApi : IIdentityApi
{
    private const string ExplorerRole = "explorer";

    private readonly IdentityModuleDbContext _dbContext;
    private readonly IDisplayNameCache _displayNameCache;

    public IdentityApi(IdentityModuleDbContext dbContext, IDisplayNameCache displayNameCache)
    {
        _dbContext = dbContext;
        _displayNameCache = displayNameCache;
    }

    public async Task<UserSearchResult> SearchUsersAsync(string text, Guid excludedUserId, int page, int pageSize)
    {
        // Only explorers take part in the social features, and only the display name (the part
        // of the address before the @) is matched, so a search never reveals e-mail domains.
        var normalizedText = text.Trim().ToUpperInvariant();
        var explorerRoleIds = _dbContext.Roles
            .Where(role => role.Name == ExplorerRole)
            .Select(role => role.Id);
        var matching = _dbContext.Users
            .Where(user => user.Id != excludedUserId)
            .Where(user => _dbContext.UserRoles.Any(userRole =>
                userRole.UserId == user.Id && explorerRoleIds.Contains(userRole.RoleId)))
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

        var items = users.Select(user => new UserDisplayName(user.Id, DisplayName.From(user.UserName!))).ToList();
        return new UserSearchResult(items, totalCount);
    }

    public async Task<UserSearchResult> SearchAllUsersAsync(string text, int page, int pageSize)
    {
        var normalizedText = text.Trim().ToUpperInvariant();
        var matching = _dbContext.Users.AsNoTracking();
        if (normalizedText.Length > 0)
        {
            matching = matching.Where(user => user.NormalizedUserName != null &&
                (user.NormalizedUserName.Contains("@")
                    ? user.NormalizedUserName.Substring(0, user.NormalizedUserName.IndexOf("@"))
                    : user.NormalizedUserName).Contains(normalizedText));
        }

        var totalCount = await matching.CountAsync();
        var offset = (int)Math.Min((page - 1L) * pageSize, int.MaxValue);
        var users = await matching
            .OrderBy(user => user.NormalizedUserName)
            .ThenBy(user => user.Id)
            .Skip(offset)
            .Take(pageSize)
            .Select(user => new { user.Id, user.UserName })
            .ToListAsync();

        var items = users.Select(user => new UserDisplayName(user.Id, DisplayName.From(user.UserName ?? string.Empty)))
            .ToList();
        return new UserSearchResult(items, totalCount);
    }

    public async Task<List<UserDisplayName>> GetDisplayNamesAsync(List<Guid> userIds)
    {
        // Names found in the cache are used as they are; the database is asked once, only for
        // the rest, so the answer is the same however many names were already cached.
        var displayNames = new List<UserDisplayName>();
        var missingUserIds = new List<Guid>();
        foreach (var userId in userIds.Distinct())
        {
            var cachedName = _displayNameCache.Find(userId);
            if (cachedName is null)
            {
                missingUserIds.Add(userId);
            }
            else
            {
                displayNames.Add(new UserDisplayName(userId, cachedName));
            }
        }

        if (missingUserIds.Count == 0)
        {
            return displayNames;
        }

        var users = await _dbContext.Users
            .Where(user => missingUserIds.Contains(user.Id))
            .Select(user => new { user.Id, user.UserName })
            .ToListAsync();

        // Only names that were found are stored; an ID without a user is asked again next time.
        foreach (var user in users)
        {
            var displayName = DisplayName.From(user.UserName!);
            _displayNameCache.Store(user.Id, displayName);
            displayNames.Add(new UserDisplayName(user.Id, displayName));
        }

        return displayNames;
    }

    public Task<bool> ExistsAsync(Guid userId)
    {
        return _dbContext.Users.AnyAsync(user => user.Id == userId);
    }

    public Task<bool> IsEmailConfirmedAsync(Guid userId)
    {
        return _dbContext.Users.AnyAsync(user => user.Id == userId && user.EmailConfirmed);
    }

    public Task<bool> IsExplorerAsync(Guid userId)
    {
        var explorerRoleIds = _dbContext.Roles
            .Where(role => role.Name == ExplorerRole)
            .Select(role => role.Id);
        return _dbContext.UserRoles.AnyAsync(userRole =>
            userRole.UserId == userId && explorerRoleIds.Contains(userRole.RoleId));
    }
}
