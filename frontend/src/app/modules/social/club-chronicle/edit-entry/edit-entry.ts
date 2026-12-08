import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { ImagePicker } from '../../../../shared/images/image-picker/image-picker';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { serverMessage } from '../../../../shared/util/server-message';
import { ChronicleEntryDto, ClubDetailsDto } from '../../api/social-api-types';
import { ClubChronicle } from '../club-chronicle';

@Component({
  imports: [FormField, ImagePicker, RouterLink],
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

  // The page loads the entry itself, because the chronicle page's state does not survive navigation.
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

  protected readonly form = form(
    signal({
      title: '',
      outingDate: '',
      place: '',
      description: '',
      images: [] as string[],
      participants: [] as { userId: string; displayName: string; selected: boolean }[],
    }),
    (path) => {
      required(path.title, { message: 'Title is required.' });
      required(path.outingDate, { message: 'Date is required.' });
      required(path.place, { message: 'Place is required.' });
      required(path.description, { message: 'Description is required.' });
    },
  );

  protected readonly selectedImage = signal<File | null>(null);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly imageError = signal<string | null>(null);

  private prefilled = false;

  constructor() {
    effect(() => {
      // Seed the form once both the entry and the club arrive from the server.
      const entry = this.entry.value();
      const club = this.club.value();
      if (entry && club && !this.prefilled) {
        this.prefilled = true;
        const participantIds = entry.participants.map((participant) => participant.userId);
        const memberIds = club.members.map((member) => member.userId);
        this.form().reset({
          title: entry.title,
          outingDate: entry.outingDate,
          place: entry.place,
          description: entry.description,
          images: [...entry.images],
          participants: [
            ...club.members.map((member) => ({
              userId: member.userId,
              displayName: member.displayName,
              selected: participantIds.includes(member.userId),
            })),
            // Former members stay checked, so saving keeps them on the entry.
            ...entry.participants
              .filter((participant) => !memberIds.includes(participant.userId))
              .map((participant) => ({
                userId: participant.userId,
                displayName: participant.displayName,
                selected: true,
              })),
          ],
        });
      }
    });
  }

  protected selectImage(file: File | null): void {
    this.imageError.set(null);
    this.selectedImage.set(file);
  }

  protected async sendImage(): Promise<void> {
    const file = this.selectedImage();
    if (file === null) {
      return;
    }
    this.pending.set(true);
    this.imageError.set(null);
    try {
      const saved = await this.imageUploading.upload(file);
      this.form.images().value.update((images) => [...images, saved.address]);
      this.selectedImage.set(null);
    } catch (failure) {
      this.imageError.set(serverMessage(failure, 'Could not upload the image.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected removeImage(index: number): void {
    this.form.images().value.update((images) => images.filter((_, i) => i !== index));
  }

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.clubChronicle.edit(this.id(), this.entryId(), {
        title: this.form.title().value(),
        outingDate: this.form.outingDate().value(),
        place: this.form.place().value(),
        description: this.form.description().value(),
        images: this.form.images().value(),
        participantIds: this.form
          .participants()
          .value()
          .filter((participant) => participant.selected)
          .map((participant) => participant.userId),
      });
      await this.router.navigate(['/social/clubs', this.id(), 'chronicle']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the entry.'));
    } finally {
      this.pending.set(false);
    }
  }
}
