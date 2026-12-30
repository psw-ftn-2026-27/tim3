namespace Identity.Core.GoogleSignIn;

public sealed class GoogleSignInSettings
{
    // Our application's ID at Google, to which a credential must be issued. It is not a secret.
    // While it is empty, sign-in with Google is unavailable.
    public string ClientId { get; set; } = "";
}
