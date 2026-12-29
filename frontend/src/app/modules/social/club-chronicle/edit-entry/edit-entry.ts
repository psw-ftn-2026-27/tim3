import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ImageAddressDto } from '../../../../shared/api/image-address-dto';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ChronicleEntryDto,
  ClubDetailsDto,
  EditChronicleEntryDto,
} from '../../api/social-api-types';
import {
  ChronicleEntryForm,
  ChronicleEntryFormValue,
} from '../chronicle-entry-form/chronicle-entry-form';
import { ClubChronicle } from '../club-chronicle';

@Component({
  imports: [ChronicleEntryForm, RouterLink],
  selector: 'app-edit-entry',
  styleUrl: './edit-entry.scss',
  templateUrl: './edit-entry.html',
})
export class EditEntry {
  private readonly clubChronicle = inject(ClubChronicle);
  private readonly imageUploading = inject(ImageUploading);
  private readonly router = inject(Router);

  readonly id = input.required<string>();
  readonly entryId = input.required<string>();

  // The page loads the entry itself, because the story page's state does not survive navigation.
  protected readonly entry = httpResource<ChronicleEntryDto>(
    () => `/api/social/clubs/${this.id()}/chronicle/${this.entryId()}`,
  );

  // The club's members are the list the participants are picked from.
  protected readonly club = httpResource<ClubDetailsDto>(() => `/api/social/clubs/${this.id()}`);

  protected readonly entryErrorStatus = computed(() => {
    const failure = this.entry.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly clubErrorStatus = computed(() => {
    const failure = this.club.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The form starts with the entry: current members are checked when they took part, and former
  // members who took part stay listed and checked, so saving keeps them on the entry.
  protected readonly formValue = computed<ChronicleEntryFormValue | null>(() => {
    const entry = this.entry.value();
    const club = this.club.value();
    if (!entry || !club) {
      return null;
    }
    const participantIds = entry.participants.map((participant) => participant.userId);
    const memberIds = club.members.map((member) => member.userId);
    return {
      kind: entry.kind,
      placement: entry.placement ?? '',
      title: entry.title,
      outingDate: entry.outingDate,
      place: entry.place,
      description: entry.description,
      images: entry.images,
      participants: [
        ...club.members.map((member) => ({
          userId: member.userId,
          displayName: member.displayName,
          selected: participantIds.includes(member.userId),
        })),
        ...entry.participants
          .filter((participant) => !memberIds.includes(participant.userId))
          .map((participant) => ({
            userId: participant.userId,
            displayName: participant.displayName,
            selected: true,
          })),
      ],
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

  protected async edit(dto: EditChronicleEntryDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.clubChronicle.edit(this.id(), this.entryId(), dto);
      await this.router.navigate(['/social/clubs', this.id(), 'chronicle', this.entryId()]);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the story.'));
    } finally {
      this.pending.set(false);
    }
  }
}
