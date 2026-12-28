using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using Identity.Core;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Email;

namespace Identity.Tests.Integration;

// Makes link tokens for Arrange. The library reads the computer's clock when it checks a token,
// so an old token is written here by hand, in the library's own format. The tests that accept a
// token just inside its lifetime prove that the format is right.
internal static class AccountLinkTokens
{
    public static string ForConfirmation(IdentityApiFactory factory, ApplicationUser user, TimeSpan age)
    {
        return Create(factory, user, new DataProtectionTokenProviderOptions().Name,
            UserManager<ApplicationUser>.ConfirmEmailTokenPurpose, age);
    }

    public static string ForPasswordReset(IdentityApiFactory factory, ApplicationUser user, TimeSpan age)
    {
        return Create(factory, user, PasswordResetTokenProvider.ProviderName,
            UserManager<ApplicationUser>.ResetPasswordTokenPurpose, age);
    }

    // Reads the token from the link in a sent message, decoded as the browser decodes it.
    public static string FromMessage(EmailMessage message)
    {
        var link = new Uri(Regex.Match(message.Body, @"http\S+").Value);
        return HttpUtility.ParseQueryString(link.Query)["token"]!;
    }

    private static string Create(IdentityApiFactory factory, ApplicationUser user, string providerName, string purpose,
        TimeSpan age)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write((DateTimeOffset.UtcNow - age).UtcTicks);
            writer.Write(user.Id.ToString());
            writer.Write(purpose);
            writer.Write(user.SecurityStamp!);
        }
        var protector = factory.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector(providerName);
        return Convert.ToBase64String(protector.Protect(stream.ToArray()));
    }
}
