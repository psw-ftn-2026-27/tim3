namespace Identity.Core.GoogleSignIn;

public enum GoogleSignInOutcome
{
    // The user has proved who they are; a ban can still stop the session.
    Accepted,
    // The credential is wrongly signed, expired, or issued to another application.
    InvalidCredential,
    // Our account with this address exists, but its address is not confirmed.
    EmailNotConfirmed
}
