namespace Identity.Core.SessionManagement;

// Either the tokens of a new session, or the ban because of which none was started.
public sealed record SessionStartResult(SessionTokens? Tokens, ActiveBan? Ban);
