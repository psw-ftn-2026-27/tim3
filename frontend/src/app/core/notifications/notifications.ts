import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { PageResult } from '../../shared/api/page-result';
import { NotificationDto } from '../../shared/api/notifications';
import { serverMessage } from '../../shared/util/server-message';
import { NotificationInbox } from './notification-inbox';
import { NotificationList } from './notification-list/notification-list';
import { UnreadNotifications } from './unread-notifications';

const PAGE_SIZE = 20;

@Component({
  imports: [NotificationList, RouterLink],
  selector: 'app-notifications',
  styleUrl: './notifications.scss',
  templateUrl: './notifications.html',
})
export class Notifications {
  private readonly notificationInbox = inject(NotificationInbox);
  private readonly unreadNotifications = inject(UnreadNotifications);
  private readonly router = inject(Router);

  // The server returns the newest notifications first. Reading the latest delivered
  // notification makes the resource load the list again each time a new one arrives.
  protected readonly notifications = httpResource<PageResult<NotificationDto>>(() => {
    this.unreadNotifications.latest();
    return `/api/notifications?page=1&pageSize=${PAGE_SIZE}`;
  });

  protected readonly items = computed(() => this.notifications.value()?.items ?? []);

  protected readonly notificationsErrorStatus = computed(() => {
    const failure = this.notifications.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly pending = signal(false);
  // The reason a command failed, shown above the list.
  protected readonly error = signal<string | null>(null);

  protected markAsRead(notificationId: string): Promise<boolean> {
    return this.run(
      () => this.notificationInbox.markAsRead(notificationId),
      'Could not mark the notification as read.',
    );
  }

  protected markAllAsRead(): Promise<boolean> {
    return this.run(
      () => this.notificationInbox.markAllAsRead(),
      'Could not mark the notifications as read.',
    );
  }

  protected deleteNotification(notificationId: string): Promise<boolean> {
    return this.run(
      () => this.notificationInbox.deleteNotification(notificationId),
      'Could not delete the notification.',
    );
  }

  // A click on a notification marks it read, then follows its link if it has one.
  // A notification without a link is only marked read, and the user stays on the list.
  protected async openNotification(notification: NotificationDto): Promise<void> {
    const marked = await this.markAsRead(notification.id);
    if (marked && notification.link !== null) {
      await this.router.navigateByUrl(notification.link);
    }
  }

  // Runs one command, then reloads the list and the count on the bell in the header.
  // On failure the list stays as it was and the server's reason shows above it.
  private async run(command: () => Promise<void>, fallback: string): Promise<boolean> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await command();
      this.notifications.reload();
      await this.unreadNotifications.reload();
      return true;
    } catch (failure) {
      this.error.set(serverMessage(failure, fallback));
      return false;
    } finally {
      this.pending.set(false);
    }
  }
}
