import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormField, form, maxLength } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { ImagePicker } from '../../../../shared/images/image-picker/image-picker';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { serverMessage } from '../../../../shared/util/server-message';
import { MyIdentityDto, ProfileVisibility } from '../../api/social-api-types';
import { ProfileEditing } from '../profile-editing';

const MAX_BIO_LENGTH = 280;
const MAX_STATUS_LENGTH = 80;

@Component({
  imports: [FormField, ImagePicker, RouterLink],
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
}
