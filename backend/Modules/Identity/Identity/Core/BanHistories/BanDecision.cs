namespace Identity.Core.BanHistories;

// What an administrator decided when banning an account. Its reason and duration are checked by Ban, so
// that an account that may not be banned at all is rejected first, for that reason.
public sealed record BanDecision(BanDuration Duration, string Reason, Guid BannedBy, DateTime BannedAt);
