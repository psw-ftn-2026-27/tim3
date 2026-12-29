namespace Identity.Core.Sessions;

// Every outcome except Renewed is sent to the client by name, as the reason of the rejection.
public enum RefreshOutcome
{
    Renewed,
    Expired,
    LoggedOut,
    PasswordChanged,
    TokenReused,
    Banned,
    // Never returned by a session: the request carries no token, or one that no session has.
    SessionNotFound
}
