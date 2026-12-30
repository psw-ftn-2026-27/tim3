using Identity.Core.SessionManagement;
using Microsoft.AspNetCore.Identity;
using Shared.Domain.Exceptions;
using Shared.Infrastructure.ExternalServices;

namespace Identity.Core.GoogleSignIn;

public sealed class GoogleSignInService
{
    private const string Provider = "Google";
    private const string ExplorerRole = "explorer";

    private readonly IGoogleCredentialVerifier _credentialVerifier;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SessionManagementService _sessionManagement;
    private readonly IUnitOfWork _unitOfWork;

    public GoogleSignInService(IGoogleCredentialVerifier credentialVerifier, UserManager<ApplicationUser> userManager,
        SessionManagementService sessionManagement, IUnitOfWork unitOfWork)
    {
        _credentialVerifier = credentialVerifier;
        _userManager = userManager;
        _sessionManagement = sessionManagement;
        _unitOfWork = unitOfWork;
    }

    public async Task<GoogleSignInResult> SignInAsync(GoogleSignInDto dto)
    {
        var verification = await _credentialVerifier.VerifyAsync(dto.Credential);
        if (verification.Outcome == ExternalServiceOutcome.Unavailable)
        {
            throw new ServiceUnavailableException("Google sign-in is not available right now.");
        }
        if (verification.Outcome == ExternalServiceOutcome.NoResult)
        {
            return new GoogleSignInResult(GoogleSignInOutcome.InvalidCredential, null);
        }

        var user = await ResolveUserAsync(verification.Value!);
        return user is null
            ? new GoogleSignInResult(GoogleSignInOutcome.EmailNotConfirmed, null)
            : new GoogleSignInResult(GoogleSignInOutcome.Accepted, await _sessionManagement.StartAsync(user));
    }

    // The account this Google user enters: the linked one, an existing one that is linked now, or a new
    // one. Null when an account with this address exists, but its address is not confirmed.
    private async Task<ApplicationUser?> ResolveUserAsync(GoogleIdentity identity)
    {
        // A linked account is found by the Google ID, because the address may have changed since.
        var linkedUser = await _userManager.FindByLoginAsync(Provider, identity.GoogleId);
        if (linkedUser is not null)
        {
            return linkedUser;
        }

        var existingUser = await _userManager.FindByEmailAsync(identity.Email);
        if (existingUser is null)
        {
            return await CreateAccountAsync(identity);
        }
        if (!existingUser.CanBeLinkedToGoogle())
        {
            return null;
        }

        await LinkAsync(existingUser, identity);
        return existingUser;
    }

    // UserManager saves on its own, so a transaction keeps the account, its role and the link together.
    private async Task<ApplicationUser> CreateAccountAsync(GoogleIdentity identity)
    {
        var user = ApplicationUser.From(identity);

        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var result = await _userManager.CreateAsync(user);
        if (!result.Succeeded)
        {
            // The same reasons as at registration, e.g. a display name that is already taken.
            throw new DomainException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, ExplorerRole);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException("Could not assign the explorer role to a user created with Google.");
        }

        await LinkAsync(user, identity);
        await transaction.CommitAsync();
        return user;
    }

    private async Task LinkAsync(ApplicationUser user, GoogleIdentity identity)
    {
        var result = await _userManager.AddLoginAsync(user, new UserLoginInfo(Provider, identity.GoogleId, Provider));
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Could not link the account to its Google account.");
        }
    }
}
