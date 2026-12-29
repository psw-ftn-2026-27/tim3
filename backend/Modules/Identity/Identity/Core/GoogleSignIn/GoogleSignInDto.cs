namespace Identity.Core.GoogleSignIn;

// Credential is the signed ID token that Google gives to the client. It is never logged or returned.
public sealed record GoogleSignInDto(string Credential);
