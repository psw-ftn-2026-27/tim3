import { HttpClient } from '@angular/common/http';
import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { firstValueFrom } from 'rxjs';
import { NotificationDto, UnreadNotificationCountDto } from '../../shared/api/notifications';
import { Auth } from '../auth/auth';

// The number of unread notifications shown on the bell in the header. It outlives every page,
// so it lives here, like the current user in Auth. It is loaded when the app opens and after
// login, the notifications page reloads it after every command, and it is cleared when the
// session ends.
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

  private readonly userId = computed(() => this.auth.user()?.id ?? null);

  // Platform exception to the Angular subset: the SignalR connection is outside the component
  // tree and must follow the user, and a session can begin or end in many ways: here, in another
  // tab, or because the server rejected a refresh. A renewed JWT keeps the user, so nothing runs.
  private readonly followUser = effect(() => {
    const userId = this.userId();
    untracked(() => {
      this.clear();
      if (userId !== null) {
        void this.reload();
        void this.connect();
      }
    });
  });

  async reload(): Promise<void> {
    const userId = this.userId();
    if (userId === null) {
      this.unread.set(0);
      return;
    }
    try {
      const result = await firstValueFrom(
        this.http.get<UnreadNotificationCountDto>('/api/notifications/unread-count'),
      );
      // An answer that arrives after the session ended belongs to the previous user.
      if (this.userId() === userId) {
        this.unread.set(result.count);
      }
    } catch {
      // The header has no place for an error, so the bell simply shows no count.
      this.unread.set(0);
    }
  }

  // Opens the connection for the logged-in user, unless it is already open.
  async connect(): Promise<void> {
    if (!this.auth.isLoggedIn() || this.connection !== null) {
      return;
    }
    const connection = new HubConnectionBuilder()
      // A WebSocket carries no Authorization header, so SignalR sends the token in the address.
      // It asks for the token again at every reconnect, when the old one may have expired.
      .withUrl('/hubs/notifications', { accessTokenFactory: () => this.auth.validAccessToken() })
      // After a dropped connection SignalR tries again on its own, a few times.
      .withAutomaticReconnect()
      .build();
    this.connection = connection;

    // The server sends this event with the new notification; only its recipient receives it.
    connection.on('notificationReceived', (notification: NotificationDto) => {
      this.unread.update((count) => count + 1);
      this.lastReceived.set(notification);
    });
    // Notifications sent while the connection was down were not delivered, so ask for the count.
    connection.onreconnected(() => void this.reload());
    // The connection is over for good: the server closed it, as it does after a ban, or SignalR
    // gave up reconnecting. A connection that clear() stopped is no longer this.connection.
    connection.onclose(() => {
      if (this.connection === connection) {
        void this.checkSession();
      }
    });

    try {
      await connection.start();
    } catch {
      // No connection means no live updates; the count still loads on the next visit or login.
    }
  }

  // Asks for a new JWT although the current one may still be valid, because only the server knows
  // whether the session is over. If it is, Auth opens the login page in every tab. If not, the user
  // stays logged in without live updates until the page is loaded again; reconnecting here could
  // repeat without end.
  private async checkSession(): Promise<void> {
    const token = this.auth.accessToken();
    if (token === null) {
      return;
    }
    try {
      await this.auth.refresh(token);
    } catch {
      // Auth has already ended a rejected session; without a connection the user stays logged in.
    }
  }

  // Closes the connection of the previous user and hides the count. The connection is forgotten
  // before it is stopped, because stop() may report the close at once.
  private clear(): void {
    const connection = this.connection;
    this.connection = null;
    void connection?.stop();
    this.unread.set(0);
    this.lastReceived.set(null);
  }
}
