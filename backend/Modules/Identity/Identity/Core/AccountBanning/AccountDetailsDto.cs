namespace Identity.Core.AccountBanning;

// Bans holds every decision, the newest first.
public sealed record AccountDetailsDto(
    Guid UserId,
    string DisplayName,
    bool IsAdministrator,
    bool IsBanned,
    DateTime? BannedUntil,
    List<BanDto> Bans);
