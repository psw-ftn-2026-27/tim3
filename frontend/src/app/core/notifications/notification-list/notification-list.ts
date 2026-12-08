import { Component, input, output } from '@angular/core';
import { NotificationDto } from '../../../shared/api/notifications';

@Component({
  selector: 'app-notification-list',
  styleUrl: './notification-list.scss',
  templateUrl: './notification-list.html',
})
export class NotificationList {
  // The notifications in the order the server returns them, newest first.
  readonly notifications = input.required<NotificationDto[]>();
  // True while a command runs, so the buttons cannot be clicked twice.
  readonly pending = input(false);

  // The notification the user clicked, to mark it read and follow its link.
  readonly openNotification = output<NotificationDto>();
  // The id of the notification to mark as read.
  readonly markAsRead = output<string>();
  // The id of the notification to delete.
  readonly deleteNotification = output<string>();

  // "Nov 15, 2026, 21:42"
  protected when(createdAt: string): string {
    return new Date(createdAt).toLocaleString('en-US', {
      day: 'numeric',
      hour: '2-digit',
      hour12: false,
      minute: '2-digit',
      month: 'short',
      year: 'numeric',
    });
  }
}
