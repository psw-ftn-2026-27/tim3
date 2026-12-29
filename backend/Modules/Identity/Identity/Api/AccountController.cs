using Identity.Core;
using Identity.Core.DTOs;
using Identity.Core.SessionManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Shared.Api;

namespace Identity.Api;

[ApiController]
[Route("api/identity")]
public sealed class AccountController : ControllerBase
{
    // The same for an unknown user, a used link and an expired one, so it tells nothing about accounts.
    private const string InvalidLink = "This link is not valid. It may have expired or already been used.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AccountEmails _accountEmails;
    private readonly SessionManagementService _sessionManagement;
    private readonly IUnitOfWork _unitOfWork;

    public AccountController(UserManager<ApplicationUser> userManager, AccountEmails accountEmails,
        SessionManagementService sessionManagement, IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _accountEmails = accountEmails;
        _sessionManagement = sessionManagement;
        _unitOfWork = unitOfWork;
    }

    [HttpGet("account")]
    [Authorize]
    public async Task<ActionResult<AccountDto>> GetMyAccount()
    {
        var user = await _userManager.FindByIdAsync(User.GetUserId().ToString());
        return user is null ? NotFound() : new AccountDto(user.Email!, user.EmailConfirmed);
    }

    [HttpPost("confirm-email")]
    public async Task<ActionResult> ConfirmEmail(ConfirmEmailDto dto)
    {
        var user = await _userManager.FindByIdAsync(dto.UserId.ToString());
        if (user is null || !await _userManager.VerifyUserTokenAsync(user,
                _userManager.Options.Tokens.EmailConfirmationTokenProvider,
                UserManager<ApplicationUser>.ConfirmEmailTokenPurpose, dto.Token))
        {
            return Rejected(InvalidLink);
        }

        // Every link carries the security stamp, so a new stamp ends this link and all earlier ones.
        // ConfirmEmailAsync would keep the stamp; this saves the confirmation and the stamp together.
        user.EmailConfirmed = true;
        return AnswerToLink(await _userManager.UpdateSecurityStampAsync(user));
    }

    [HttpPost("resend-confirmation")]
    [Authorize]
    public async Task<ActionResult> ResendConfirmation()
    {
        var user = await _userManager.FindByIdAsync(User.GetUserId().ToString());
        if (user is null)
        {
            return NotFound();
        }
        if (user.EmailConfirmed)
        {
            return Rejected("Your email address is already confirmed.");
        }

        await _accountEmails.SendConfirmationAsync(user);
        return NoContent();
    }

    // The answer is the same whether or not the account exists.
    [HttpPost("forgot-password")]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user is not null)
        {
            await _accountEmails.SendPasswordResetAsync(user);
        }
        return NoContent();
    }

    [HttpPost("reset-password")]
    public async Task<ActionResult> ResetPassword(ResetPasswordDto dto)
    {
        var user = await _userManager.FindByIdAsync(dto.UserId.ToString());
        if (user is null)
        {
            return Rejected(InvalidLink);
        }

        // A new password also gives the account a new security stamp, so the link works once.
        return AnswerToLink(await SetPasswordAsync(user,
            () => _userManager.ResetPasswordAsync(user, dto.Token, dto.NewPassword)));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult> ChangePassword(ChangePasswordDto dto)
    {
        var user = await _userManager.FindByIdAsync(User.GetUserId().ToString());
        return user is null
            ? NotFound()
            : Answer(await SetPasswordAsync(user,
                () => _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword)));
    }

    // UserManager saves the password itself, so a transaction keeps the new password and the end of
    // all sessions together. A rejected password leaves the transaction uncommitted.
    private async Task<IdentityResult> SetPasswordAsync(ApplicationUser user, Func<Task<IdentityResult>> setPassword)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var result = await setPassword();
        if (result.Succeeded)
        {
            await _sessionManagement.EndAllAsync(user.Id);
            await transaction.CommitAsync();
        }
        return result;
    }

    private ActionResult AnswerToLink(IdentityResult result)
    {
        // A concurrency failure means that two requests used the same link at once and this one lost.
        var linkIsInvalid = result.Errors.Any(error => error.Code
            is nameof(IdentityErrorDescriber.InvalidToken) or nameof(IdentityErrorDescriber.ConcurrencyFailure));
        return linkIsInvalid ? Rejected(InvalidLink) : Answer(result);
    }

    private ActionResult Answer(IdentityResult result)
    {
        return result.Succeeded
            ? NoContent()
            : Rejected(string.Join(" ", result.Errors.Select(error => error.Description)));
    }

    private ObjectResult Rejected(string reason)
    {
        return Problem(statusCode: StatusCodes.Status400BadRequest, title: reason);
    }
}
