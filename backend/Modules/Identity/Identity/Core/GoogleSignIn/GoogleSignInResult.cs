using Identity.Core.SessionManagement;

namespace Identity.Core.GoogleSignIn;

// Session is present only when the outcome is Accepted.
public sealed record GoogleSignInResult(GoogleSignInOutcome Outcome, SessionStartResult? Session);
