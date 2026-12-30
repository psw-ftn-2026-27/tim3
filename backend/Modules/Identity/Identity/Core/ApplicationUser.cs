using Microsoft.AspNetCore.Identity;

namespace Identity.Core;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    // Google has already confirmed the address, so the user does not confirm it again.
    public static ApplicationUser From(GoogleIdentity identity)
    {
        return new ApplicationUser { UserName = identity.Email, Email = identity.Email, EmailConfirmed = true };
    }

    // An unconfirmed account may have been made by someone who does not own the address,
    // and linking it would let that person into the owner's account.
    public bool CanBeLinkedToGoogle()
    {
        return EmailConfirmed;
    }
}
