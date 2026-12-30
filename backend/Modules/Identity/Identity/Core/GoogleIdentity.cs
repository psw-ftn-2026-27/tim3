using Shared.Domain.Exceptions;

namespace Identity.Core;

// Who the user is at Google. It cannot exist with an address that Google has not confirmed.
public sealed record GoogleIdentity
{
    // Google's permanent mark of the account; it stays the same when the address changes.
    public string GoogleId { get; }
    public string Email { get; }

    public GoogleIdentity(string googleId, string email, bool emailConfirmed)
    {
        if (!emailConfirmed)
        {
            throw new DomainException("Google has not confirmed the email address of this Google account.");
        }
        GoogleId = googleId;
        Email = email;
    }
}
