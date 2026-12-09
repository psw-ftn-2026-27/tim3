import { Component, effect, input, output, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { ImageAddressDto } from '../../../../shared/api/image-address-dto';
import { ImagePicker } from '../../../../shared/images/image-picker/image-picker';
import { EntryKind, Placement, RecordChronicleEntryDto } from '../../api/social-api-types';

export interface ChronicleEntryFormValue {
  kind: EntryKind;
  // An empty placement means none is picked; an outing never has one.
  placement: Placement | '';
  title: string;
  outingDate: string;
  place: string;
  description: string;
  images: string[];
  participants: { userId: string; displayName: string; selected: boolean }[];
}

@Component({
  imports: [FormField, ImagePicker],
  selector: 'app-chronicle-entry-form',
  styleUrl: './chronicle-entry-form.scss',
  templateUrl: './chronicle-entry-form.html',
})
export class ChronicleEntryForm {
  // The values the form starts with: empty fields and the club's members for a new entry, the
  // entry and its participants for an edit.
  readonly initial = input.required<ChronicleEntryFormValue>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  // The page uploads the picked photo and passes its address back here.
  readonly uploadedImage = input<ImageAddressDto | null>(null);
  readonly imagePending = input(false);
  readonly imageError = input<string | null>(null);

  // Record and edit send the same fields, so both pages take this shape.
  readonly save = output<RecordChronicleEntryDto>();
  readonly imageSend = output<File>();

  protected readonly form = form(
    signal<ChronicleEntryFormValue>({
      kind: 'Outing',
      placement: '',
      title: '',
      outingDate: '',
      place: '',
      description: '',
      images: [],
      participants: [],
    }),
    (path) => {
      required(path.placement, {
        message: 'Placement is required for a competition.',
        when: ({ valueOf }) => valueOf(path.kind) === 'Competition',
      });
      required(path.title, { message: 'Title is required.' });
      required(path.outingDate, { message: 'Date is required.' });
      required(path.place, { message: 'Place is required.' });
      required(path.description, { message: 'Description is required.' });
    },
  );

  // The photo file picked but not uploaded yet.
  protected readonly selectedImage = signal<File | null>(null);

  private prefilled = false;
  // The upload already added to the photos, so a change of the photos does not add it again.
  private addedUpload: ImageAddressDto | null = null;

  constructor() {
    effect(() => {
      // Seed the form once with the values the page passes in.
      const initial = this.initial();
      if (!this.prefilled) {
        this.prefilled = true;
        this.form().reset({
          ...initial,
          images: [...initial.images],
          participants: initial.participants.map((participant) => ({ ...participant })),
        });
      }
    });

    effect(() => {
      // Add each uploaded photo once; every upload brings a new object, even for the same photo.
      const uploaded = this.uploadedImage();
      if (uploaded !== null && uploaded !== this.addedUpload) {
        this.addedUpload = uploaded;
        this.form.images().value.update((images) => [...images, uploaded.address]);
      }
    });
  }

  protected sendImage(): void {
    const file = this.selectedImage();
    if (file !== null) {
      this.imageSend.emit(file);
      this.selectedImage.set(null);
    }
  }

  protected removeImage(index: number): void {
    this.form.images().value.update((images) => images.filter((_, i) => i !== index));
  }

  // Going back to an outing drops the picked placement, so it is never sent with an outing.
  protected clearPlacement(): void {
    this.form.placement().value.set('');
  }

  protected submitForm(event: Event): void {
    event.preventDefault();
    const placement = this.form.placement().value();
    this.save.emit({
      kind: this.form.kind().value(),
      placement: placement === '' ? null : placement,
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
  }
}
