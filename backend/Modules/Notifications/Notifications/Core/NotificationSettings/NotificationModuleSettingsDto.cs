namespace Notifications.Core.NotificationSettings;

public sealed record NotificationModuleSettingsDto(string Module, List<NotificationTypeSettingDto> Types);
