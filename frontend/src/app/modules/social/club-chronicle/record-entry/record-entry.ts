import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ImageAddressDto } from '../../../../shared/api/image-address-dto';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { serverMessage } from '../../../../shared/util/server-message';
import { ClubDetailsDto, RecordChronicleEntryDto } from '../../api/social-api-types';
import {
  ChronicleEntryForm,
  ChronicleEntryFormValue,
} from '../chronicle-entry-form/chronicle-entry-form';
import { ClubChronicle } from '../club-chronicle';

@Component({
  imports: [ChronicleEntryForm, RouterLink],
  selector: 'app-record-entry',
  styleUrl: './record-entry.scss',
  templateUrl: './record-entry.html',
})
export class RecordEntry {
  private readonly clubChronicle = inject(ClubChronicle);
  private readonly imageUploading = inject(ImageUploading);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  // The club's members are the list the participants are picked from.
  protected readonly club = httpResource<ClubDetailsDto>(() => `/api/social/clubs/${this.id()}`);

  protected readonly clubErrorStatus = computed(() => {
    const failure = this.club.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // A new entry starts as an outing with empty fields, with one unchecked box per member.
  protected readonly formValue = computed<ChronicleEntryFormValue | null>(() => {
    const club = this.club.value();
    if (!club) {
      return null;
    }
    return {
      kind: 'Outing',
      placement: '',
      title: '',
      outingDate: '',
      place: '',
      description: '',
      images: [],
      participants: club.members.map((member) => ({
        userId: member.userId,
        displayName: member.displayName,
        selected: false,
      })),
    };
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  // The last uploaded photo; the form adds it to its photos.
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

  protected async record(dto: RecordChronicleEntryDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.clubChronicle.record(this.id(), dto);
      await this.router.navigate(['/social/clubs', this.id(), 'chronicle']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the entry.'));
    } finally {
      this.pending.set(false);
    }
  }
}
