import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class NotificationInbox {
  private readonly http = inject(HttpClient);

  async markAsRead(notificationId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`/api/notifications/${notificationId}/read`, null));
  }

  async markAllAsRead(): Promise<void> {
    await firstValueFrom(this.http.post<void>('/api/notifications/read-all', null));
  }

  async deleteNotification(notificationId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`/api/notifications/${notificationId}`));
  }
}
