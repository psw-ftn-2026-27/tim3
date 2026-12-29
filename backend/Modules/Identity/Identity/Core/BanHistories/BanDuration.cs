namespace Identity.Core.BanHistories;

// Starts at 1, so a request that leaves the duration out is rejected instead of meaning 7 days.
public enum BanDuration
{
    SevenDays = 1,
    ThirtyDays,
    Permanent
}
