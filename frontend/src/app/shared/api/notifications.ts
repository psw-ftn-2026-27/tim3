export interface NotificationDto {
  id: string;
  title: string;
  text: string;
  link: string | null;
  createdAt: string;
  isRead: boolean;
}

export interface UnreadNotificationCountDto {
  count: number;
}

export interface NotificationTypeSettingDto {
  key: string;
  displayName: string;
  enabled: boolean;
}

export interface NotificationModuleSettingsDto {
  module: string;
  types: NotificationTypeSettingDto[];
}

export interface SetTypeEnabledDto {
  enabled: boolean;
}
