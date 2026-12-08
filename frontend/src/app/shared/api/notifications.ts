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
