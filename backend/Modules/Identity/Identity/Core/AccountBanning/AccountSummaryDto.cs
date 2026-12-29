namespace Identity.Core.AccountBanning;

// A banned account without BannedUntil is banned permanently.
public sealed record AccountSummaryDto(Guid UserId, string DisplayName, bool IsBanned, DateTime? BannedUntil);
