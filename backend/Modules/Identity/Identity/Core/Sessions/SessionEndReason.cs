namespace Identity.Core.Sessions;

public enum SessionEndReason
{
    LoggedOut,
    PasswordChanged,
    TokenReused,
    Banned
}
