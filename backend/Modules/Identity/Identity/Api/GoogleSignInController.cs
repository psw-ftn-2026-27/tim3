using Identity.Core.DTOs;
using Identity.Core.GoogleSignIn;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Api;

[ApiController]
[Route("api/identity")]
public sealed class GoogleSignInController : ControllerBase
{
    private const string ConfirmEmailFirst =
        "An account with this email address already exists, but the address is not confirmed. "
        + "Set a new password through \"forgot password\", log in with it, confirm the address in the bar "
        + "at the top of the page, then choose your Google account again.";

    private readonly GoogleSignInService _googleSignIn;

    public GoogleSignInController(GoogleSignInService googleSignIn)
    {
        _googleSignIn = googleSignIn;
    }

    [HttpPost("google-sign-in")]
    public async Task<ActionResult<AccessTokenDto>> SignInWithGoogle(GoogleSignInDto dto)
    {
        var result = await _googleSignIn.SignInAsync(dto);
        return result.Outcome switch
        {
            GoogleSignInOutcome.InvalidCredential => Problem(statusCode: StatusCodes.Status401Unauthorized,
                title: "Google sign-in failed. Try again."),
            GoogleSignInOutcome.EmailNotConfirmed => Problem(statusCode: StatusCodes.Status400BadRequest,
                title: ConfirmEmailFirst,
                extensions: new Dictionary<string, object?> { ["reason"] = result.Outcome.ToString() }),
            _ => this.AnswerToSessionStart(result.Session!)
        };
    }
}
