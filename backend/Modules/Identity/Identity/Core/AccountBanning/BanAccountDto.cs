using Identity.Core.BanHistories;

namespace Identity.Core.AccountBanning;

public sealed record BanAccountDto(BanDuration Duration, string Reason);
