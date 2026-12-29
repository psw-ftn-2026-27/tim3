namespace Identity.Core.SessionManagement;

// What a banned user may see after proving who they are. BannedUntil is empty for a permanent ban.
public sealed record ActiveBan(string Reason, DateTime? BannedUntil);
