import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { ImagePicker } from '../../../../shared/images/image-picker/image-picker';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { serverMessage } from '../../../../shared/util/server-message';
import { ClubDetailsDto } from '../../api/social-api-types';
import { ClubChronicle } from '../club-chronicle';

@Component({
  imports: [FormField, ImagePicker, RouterLink],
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
      // Put one checkbox per member into the form once the club arrives from the server.
      const club = this.club.value();
      if (club && !this.prefilled) {
        this.prefilled = true;
        this.form.participants().value.set(
          club.members.map((member) => ({
            userId: member.userId,
            displayName: member.displayName,
            selected: false,
          })),
        );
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
      await this.clubChronicle.record(this.id(), {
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
