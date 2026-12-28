namespace Identity.Core;

public sealed class AccountLinkSettings
{
    // The address of the client application, which the links in messages open.
    public string ClientUrl { get; set; } = "";
}
