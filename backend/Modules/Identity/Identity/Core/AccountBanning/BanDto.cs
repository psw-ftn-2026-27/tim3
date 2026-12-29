using Identity.Core.BanHistories;

namespace Identity.Core.AccountBanning;

// BannedBy and LiftedBy are the display names of the administrators who decided.
public sealed record BanDto(
    Guid Id,
    BanDuration Duration,
    string Reason,
    string BannedBy,
    DateTime BannedAt,
    DateTime? BannedUntil,
    string? LiftedBy,
    DateTime? LiftedAt);
