import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { ImageAddressDto } from '../../../../shared/api/image-address-dto';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { serverMessage } from '../../../../shared/util/server-message';
import { ClubDetailsDto, UpdateClubDto } from '../../api/social-api-types';
import { ClubForm } from '../club-form/club-form';
import { ClubManagement } from '../club-management';

@Component({
  imports: [ClubForm, RouterLink],
  selector: 'app-edit-club',
  styleUrl: './edit-club.scss',
  templateUrl: './edit-club.html',
})
export class EditClub {
  private readonly clubManagement = inject(ClubManagement);
  private readonly imageUploading = inject(ImageUploading);
  private readonly router = inject(Router);
  private readonly auth = inject(Auth);

  readonly id = input.required<string>();

  protected readonly club = httpResource<ClubDetailsDto>(() => `/api/social/clubs/${this.id()}`);

  protected readonly clubErrorStatus = computed(() => {
    const failure = this.club.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // Hiding the form is only display; the server decides who may change the club.
  protected readonly isOwner = computed(
    () => this.club.hasValue() && this.club.value().ownerId === this.auth.user()?.id,
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  // The last uploaded image; the form adds it to its images.
  protected readonly uploadedImage = signal<ImageAddressDto | null>(null);
  protected readonly imagePending = signal(false);
  protected readonly imageError = signal<string | null>(null);

  protected async uploadImage(file: File): Promise<void> {
    this.imagePending.set(true);
    this.imageError.set(null);
    try {
      this.uploadedImage.set(await this.imageUploading.upload(file));
    } catch (failure) {
      this.imageError.set(serverMessage(failure, 'Could not upload the image.'));
    } finally {
      this.imagePending.set(false);
    }
  }

  protected async update(dto: UpdateClubDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.clubManagement.update(this.id(), dto);
      await this.router.navigate(['/social/clubs', this.id()]);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not update the club.'));
    } finally {
      this.pending.set(false);
    }
  }
}
