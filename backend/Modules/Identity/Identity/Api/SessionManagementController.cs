using Identity.Core.DTOs;
using Identity.Core.SessionManagement;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Api;

// Without [Authorize]: the cookie authenticates the caller, because the JWT may already have expired.
[ApiController]
[Route("api/identity")]
public sealed class SessionManagementController : ControllerBase
{
    private readonly SessionManagementService _sessionManagement;

    public SessionManagementController(SessionManagementService sessionManagement)
    {
        _sessionManagement = sessionManagement;
    }

    // A rejection keeps the cookie, so every tab of the browser learns the same reason.
    [HttpPost("refresh")]
    public async Task<ActionResult<AccessTokenDto>> Refresh()
    {
        var result = await _sessionManagement.RefreshAsync(RefreshTokenCookie.Read(Request));
        if (result.Tokens is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "The session cannot be refreshed.",
                extensions: new Dictionary<string, object?> { ["reason"] = result.Outcome.ToString() });
        }

        RefreshTokenCookie.Write(Response, result.Tokens);
        return new AccessTokenDto(result.Tokens.AccessToken);
    }

    [HttpPost("logout")]
    public async Task<ActionResult> Logout()
    {
        await _sessionManagement.EndAsync(RefreshTokenCookie.Read(Request));
        RefreshTokenCookie.Delete(Response);
        return NoContent();
    }
}
