using Identity.Core.DTOs;
using Identity.Core.SessionManagement;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Api;

// The same answer wherever a session starts: tokens for the user, or the ban because of which there are none.
internal static class SessionStartAnswer
{
    public static ActionResult<AccessTokenDto> AnswerToSessionStart(this ControllerBase controller, SessionStartResult result)
    {
        if (result.Tokens is null)
        {
            return controller.Problem(statusCode: StatusCodes.Status403Forbidden, title: "This account is banned.",
                extensions: new Dictionary<string, object?>
                {
                    ["reason"] = "Banned",
                    ["banReason"] = result.Ban!.Reason,
                    ["bannedUntil"] = result.Ban.BannedUntil
                });
        }

        RefreshTokenCookie.Write(controller.Response, result.Tokens);
        return new AccessTokenDto(result.Tokens.AccessToken);
    }
}
