import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { UnreadNotificationCountDto } from '../../shared/api/notifications';
import { Auth } from '../auth/auth';

// The number of unread notifications shown on the bell in the header. It outlives every page,
// so it lives here, like the current user in Auth. It is loaded when the app opens and after
// login, the notifications page reloads it after every command, and logout clears it.
@Injectable({ providedIn: 'root' })
export class UnreadNotifications {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(Auth);
  private readonly unread = signal(0);

  readonly count = computed(() => this.unread());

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

  clear(): void {
    this.unread.set(0);
  }
}
