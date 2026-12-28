using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Shared.Infrastructure.Email;

namespace Identity.Core;

// Writes the messages that carry an account link and leaves them for sending in the background.
public sealed class AccountEmails
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly EmailQueue _emailQueue;
    private readonly AccountLinkSettings _settings;

    public AccountEmails(UserManager<ApplicationUser> userManager, EmailQueue emailQueue,
        IOptions<AccountLinkSettings> settings)
    {
        _userManager = userManager;
        _emailQueue = emailQueue;
        _settings = settings.Value;
    }

    public async Task SendConfirmationAsync(ApplicationUser user)
    {
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        _emailQueue.Enqueue(new EmailMessage(user.Email!, "Confirm your Explorer email address",
            $"""
            Welcome to Explorer!

            Open this link to confirm your email address. It works once and is valid for 24 hours:
            {Link("confirm-email", user, token)}

            If you did not create an account, ignore this message.
            """));
    }

    public async Task SendPasswordResetAsync(ApplicationUser user)
    {
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        _emailQueue.Enqueue(new EmailMessage(user.Email!, "Reset your Explorer password",
            $"""
            Open this link to choose a new password. It works once and is valid for 30 minutes:
            {Link("reset-password", user, token)}

            If you did not ask for a new password, ignore this message; your password stays the same.
            """));
    }

    private string Link(string page, ApplicationUser user, string token)
    {
        return $"{_settings.ClientUrl.TrimEnd('/')}/{page}?userId={user.Id}&token={Uri.EscapeDataString(token)}";
    }
}
