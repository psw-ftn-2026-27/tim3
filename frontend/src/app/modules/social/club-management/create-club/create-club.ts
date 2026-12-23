import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ImageAddressDto } from '../../../../shared/api/image-address-dto';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { serverMessage } from '../../../../shared/util/server-message';
import { CreateClubDto } from '../../api/social-api-types';
import { ClubForm } from '../club-form/club-form';
import { ClubManagement } from '../club-management';

@Component({
  imports: [ClubForm, RouterLink],
  selector: 'app-create-club',
  styleUrl: './create-club.scss',
  templateUrl: './create-club.html',
})
export class CreateClub {
  private readonly clubManagement = inject(ClubManagement);
  private readonly imageUploading = inject(ImageUploading);
  private readonly router = inject(Router);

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

  // The new club's page opens, so the owner can invite members right away.
  protected async create(dto: CreateClubDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      const clubId = await this.clubManagement.create(dto);
      await this.router.navigate(['/social/clubs', clubId]);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the club.'));
    } finally {
      this.pending.set(false);
    }
  }
}
