import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SetTypeEnabledDto } from '../../../shared/api/notifications';

@Injectable({ providedIn: 'root' })
export class NotificationSettings {
  private readonly http = inject(HttpClient);

  async setTypeEnabled(typeKey: string, setting: SetTypeEnabledDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`/api/notifications/preferences/${typeKey}`, setting));
  }
}
