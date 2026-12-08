import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { firstValueFrom } from 'rxjs';
import { NotificationDto, UnreadNotificationCountDto } from '../../shared/api/notifications';
import { Auth } from '../auth/auth';

// The number of unread notifications shown on the bell in the header. It outlives every page,
// so it lives here, like the current user in Auth. It is loaded when the app opens and after
// login, the notifications page reloads it after every command, and logout clears it.
// While the user is logged in, a SignalR connection to the server delivers each new
// notification the moment it is sent, so the bell goes up without a page refresh.
@Injectable({ providedIn: 'root' })
export class UnreadNotifications {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(Auth);
  private readonly unread = signal(0);
  private readonly lastReceived = signal<NotificationDto | null>(null);
  private connection: HubConnection | null = null;

  readonly count = computed(() => this.unread());
  // The newest notification delivered through the connection. The notifications page reads
  // it in its resource, so the list reloads whenever a new notification arrives.
  readonly latest = computed(() => this.lastReceived());

  async reload(): Promise<void> {
    if (!this.auth.isLoggedIn()) {
      this.unread.set(0);
      return;
    }
    try {
      const result = await firstValueFrom(
        this.http.get<UnreadNotificationCountDto>('/api/notifications/unread-count'),
      );
      this.unread.set(result.count);
    } catch {
      // The header has no place for an error, so the bell simply shows no count.
      this.unread.set(0);
    }
  }

  // Opens the connection for the logged-in user. Called when the app opens and after login.
  async connect(): Promise<void> {
    if (!this.auth.isLoggedIn() || this.connection !== null) {
      return;
    }
    this.connection = new HubConnectionBuilder()
      // A WebSocket carries no Authorization header, so SignalR sends the token in the address.
      .withUrl('/hubs/notifications', { accessTokenFactory: () => this.auth.accessToken() ?? '' })
      // After a dropped connection SignalR tries again on its own, a few times.
      .withAutomaticReconnect()
      .build();

    // The server sends this event with the new notification; only its recipient receives it.
    this.connection.on('notificationReceived', (notification: NotificationDto) => {
      this.unread.update((count) => count + 1);
      this.lastReceived.set(notification);
    });
    // Notifications sent while the connection was down were not delivered, so ask for the count.
    this.connection.onreconnected(() => void this.reload());

    try {
      await this.connection.start();
    } catch {
      // No connection means no live updates; the count still loads on the next visit or login.
    }
  }

  // Called at logout: closes the connection and hides the count.
  clear(): void {
    void this.connection?.stop();
    this.connection = null;
    this.unread.set(0);
    this.lastReceived.set(null);
  }
}
