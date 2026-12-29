using Identity.Core;
using Identity.Core.DTOs;
using Identity.Core.SessionManagement;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Api;

[ApiController]
[Route("api/identity")]
public sealed class IdentityController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SessionManagementService _sessionManagement;
    private readonly AccountEmails _accountEmails;

    public IdentityController(UserManager<ApplicationUser> userManager,
        SessionManagementService sessionManagement, AccountEmails accountEmails)
    {
        _userManager = userManager;
        _sessionManagement = sessionManagement;
        _accountEmails = accountEmails;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AccessTokenDto>> Register(RegisterDto dto)
    {
        var user = new ApplicationUser { UserName = dto.Email, Email = dto.Email };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            var reasons = string.Join(" ", result.Errors.Select(error => error.Description));
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: reasons);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "explorer");
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException("Could not assign the explorer role to a registered user.");
        }

        await _accountEmails.SendConfirmationAsync(user);

        return await StartSessionAsync(user);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AccessTokenDto>> Login(LoginDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user is null || !await _userManager.CheckPasswordAsync(user, dto.Password))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid email or password.");
        }

        return await StartSessionAsync(user);
    }

    private async Task<AccessTokenDto> StartSessionAsync(ApplicationUser user)
    {
        var tokens = await _sessionManagement.StartAsync(user);
        RefreshTokenCookie.Write(Response, tokens);
        return new AccessTokenDto(tokens.AccessToken);
    }
}
