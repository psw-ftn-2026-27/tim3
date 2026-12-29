import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormField, form, maxLength } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { ImagePicker } from '../../../../shared/images/image-picker/image-picker';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  MyIdentityDto,
  ProfileVisibility,
  RecommendationSettingsDto,
} from '../../api/social-api-types';
import { ProfileEditing } from '../profile-editing';
import { RecommendationSettings } from '../recommendation-settings/recommendation-settings';

const MAX_BIO_LENGTH = 280;
const MAX_STATUS_LENGTH = 80;

@Component({
  imports: [FormField, ImagePicker, RecommendationSettings, RouterLink],
  selector: 'app-edit-identity',
  styleUrl: './edit-identity.scss',
  templateUrl: './edit-identity.html',
})
export class EditIdentity {
  private readonly profileEditing = inject(ProfileEditing);
  private readonly imageUploading = inject(ImageUploading);
  private readonly router = inject(Router);

  protected readonly identity = httpResource<MyIdentityDto>(() => '/api/social/profile/identity');

  protected readonly identityErrorStatus = computed(() => {
    const failure = this.identity.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly form = form(
    signal({
      bio: '',
      bioVisibility: 'Everyone' as ProfileVisibility,
      readinessStatus: '',
      readinessStatusVisibility: 'Everyone' as ProfileVisibility,
      completedToursVisibility: 'Everyone' as ProfileVisibility,
      achievementsVisibility: 'Everyone' as ProfileVisibility,
    }),
    (path) => {
      maxLength(path.bio, MAX_BIO_LENGTH, {
        message: `The bio cannot be longer than ${MAX_BIO_LENGTH} characters.`,
      });
      maxLength(path.readinessStatus, MAX_STATUS_LENGTH, {
        message: `The status cannot be longer than ${MAX_STATUS_LENGTH} characters.`,
      });
    },
  );

  // The avatar is a single address, kept apart from the form like an uploaded image.
  protected readonly avatarUrl = signal<string | null>(null);
  protected readonly selected = signal<File | null>(null);
  protected readonly uploading = signal(false);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // The recommendation settings are saved on their own, so they have their own state.
  protected readonly settings = httpResource<RecommendationSettingsDto>(
    () => '/api/social/recommendation-settings',
  );

  protected readonly settingsErrorStatus = computed(() => {
    const failure = this.settings.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly settingsPending = signal(false);
  protected readonly settingsError = signal<string | null>(null);

  private prefilled = false;

  constructor() {
    effect(() => {
      // Seed the form once the owner's identity arrives; a fresh profile seeds empty values.
      // The value of a failed request cannot be read, so hasValue() is asked first.
      const identity = this.identity.hasValue() ? this.identity.value() : null;
      if (identity !== null && !this.prefilled) {
        this.prefilled = true;
        this.avatarUrl.set(identity.avatarUrl);
        this.form().reset({
          bio: identity.bio,
          bioVisibility: identity.bioVisibility,
          readinessStatus: identity.readinessStatus,
          readinessStatusVisibility: identity.readinessStatusVisibility,
          completedToursVisibility: identity.completedToursVisibility,
          achievementsVisibility: identity.achievementsVisibility,
        });
      }
    });
  }

  protected pickAvatar(file: File | null): void {
    this.error.set(null);
    this.selected.set(file);
  }

  protected async uploadAvatar(): Promise<void> {
    const file = this.selected();
    if (file === null) {
      return;
    }
    this.uploading.set(true);
    this.error.set(null);
    try {
      const saved = await this.imageUploading.upload(file);
      this.avatarUrl.set(saved.address);
      this.selected.set(null);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not upload the image.'));
    } finally {
      this.uploading.set(false);
    }
  }

  protected removeAvatar(): void {
    this.avatarUrl.set(null);
  }

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.error.set(null);
    this.pending.set(true);
    try {
      await this.profileEditing.updateIdentity({
        avatarUrl: this.avatarUrl(),
        bio: this.form.bio().value(),
        bioVisibility: this.form.bioVisibility().value(),
        readinessStatus: this.form.readinessStatus().value(),
        readinessStatusVisibility: this.form.readinessStatusVisibility().value(),
        completedToursVisibility: this.form.completedToursVisibility().value(),
        achievementsVisibility: this.form.achievementsVisibility().value(),
      });
      await this.router.navigate(['/social/profile']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save your profile.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async optOut(): Promise<void> {
    await this.saveSettings(() => this.profileEditing.optOutOfRecommendations());
  }

  protected async optIn(): Promise<void> {
    await this.saveSettings(() => this.profileEditing.optInToRecommendations());
  }

  // Reloads only the settings, never the identity, so unsaved changes in the form stay.
  private async saveSettings(command: () => Promise<void>): Promise<void> {
    this.settingsError.set(null);
    this.settingsPending.set(true);
    try {
      await command();
      this.settings.reload();
    } catch (failure) {
      this.settingsError.set(
        serverMessage(failure, 'Could not save your recommendation settings.'),
      );
    } finally {
      this.settingsPending.set(false);
      // The browser drops the focus from a disabled button. It is given back, unless the user
      // has moved on to the form in the meantime.
      if (document.activeElement === document.body) {
        focusElement('recommendations-button');
      }
    }
  }
}
