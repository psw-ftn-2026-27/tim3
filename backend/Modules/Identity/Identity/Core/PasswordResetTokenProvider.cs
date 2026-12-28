using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Core;

// The library's token provider has one lifetime for all of its tokens. A reset link opens the
// account, so it gets a provider of its own with a shorter one.
public sealed class PasswordResetTokenProvider : DataProtectorTokenProvider<ApplicationUser>
{
    public const string ProviderName = "PasswordReset";

    public PasswordResetTokenProvider(IDataProtectionProvider protectionProvider,
        IOptions<PasswordResetTokenProviderOptions> options, ILogger<PasswordResetTokenProvider> logger)
        : base(protectionProvider, options, logger) { }
}

public sealed class PasswordResetTokenProviderOptions : DataProtectionTokenProviderOptions
{
    public PasswordResetTokenProviderOptions()
    {
        Name = PasswordResetTokenProvider.ProviderName;
        TokenLifespan = TimeSpan.FromMinutes(30);
    }
}
