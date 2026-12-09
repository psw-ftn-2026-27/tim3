import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  NotificationModuleSettingsDto,
  NotificationTypeSettingDto,
} from '../../../../shared/api/notifications';
import { serverMessage } from '../../../../shared/util/server-message';
import { NotificationSettings } from '../notification-settings';

@Component({
  imports: [RouterLink],
  selector: 'app-notification-preferences',
  styleUrl: './notification-preferences.scss',
  templateUrl: './notification-preferences.html',
})
export class NotificationPreferences {
  private readonly notificationSettings = inject(NotificationSettings);

  // Every registered notification type, grouped by module, each marked enabled or not.
  protected readonly modules = httpResource<NotificationModuleSettingsDto[]>(
    () => '/api/notifications/preferences',
  );

  protected readonly modulesErrorStatus = computed(() => {
    const failure = this.modules.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly pending = signal(false);
  // The reason saving a choice failed, shown above the list.
  protected readonly error = signal<string | null>(null);

  // A switch always shows the state saved on the server. The click does not tick the box
  // itself: the choice is saved first, and after success the list loads again with the new
  // state. After a failure the box keeps its previous state and the reason shows above it.
  protected async toggle(event: Event, type: NotificationTypeSettingDto): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.notificationSettings.setTypeEnabled(type.key, { enabled: !type.enabled });
      this.modules.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save your choice.'));
    } finally {
      this.pending.set(false);
    }
  }
}
