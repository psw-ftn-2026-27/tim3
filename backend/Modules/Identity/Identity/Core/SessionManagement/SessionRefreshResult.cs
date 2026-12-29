using Identity.Core.Sessions;

namespace Identity.Core.SessionManagement;

// Tokens are present only when the outcome is Renewed.
public sealed record SessionRefreshResult(RefreshOutcome Outcome, SessionTokens? Tokens);
