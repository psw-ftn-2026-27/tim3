using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notifications.Core.NotificationSettings;
using Shared.Api;

namespace Notifications.Api;

// The user always comes from the token, never from the request (P4).
[ApiController]
[Route("api/notifications/preferences")]
[Authorize]
public sealed class NotificationSettingsController : ControllerBase
{
    private readonly NotificationSettingsService _settingsService;
    private readonly NotificationSettingsQueries _settingsQueries;

    public NotificationSettingsController(NotificationSettingsService settingsService, NotificationSettingsQueries settingsQueries)
    {
        _settingsService = settingsService;
        _settingsQueries = settingsQueries;
    }

    [HttpGet]
    public async Task<ActionResult<List<NotificationModuleSettingsDto>>> GetPreferences()
    {
        return await _settingsQueries.GetPreferencesAsync(User.GetUserId());
    }

    [HttpPut("{typeKey}")]
    public async Task<ActionResult> SetTypeEnabled(string typeKey, SetTypeEnabledDto dto)
    {
        await _settingsService.SetTypeEnabledAsync(User.GetUserId(), typeKey, dto.Enabled);
        return NoContent();
    }
}
