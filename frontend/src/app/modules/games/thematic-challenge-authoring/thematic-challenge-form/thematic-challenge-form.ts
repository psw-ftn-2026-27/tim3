import { Component, computed, effect, input, output, signal } from '@angular/core';
import { FormField, form, min, required } from '@angular/forms/signals';
import { ImagePicker } from '../../../../shared/images/image-picker/image-picker';
import { CreateThematicChallengeDto, PlaceKind } from '../../api/games-api-types';

export interface ThematicChallengeFormValue {
  name: string;
  description: string | null;
  placeKind: PlaceKind;
  placeName: string;
  experienceGained: number;
  image: string | null;
}

@Component({
  imports: [FormField, ImagePicker],
  selector: 'app-thematic-challenge-form',
  styleUrl: './thematic-challenge-form.scss',
  templateUrl: './thematic-challenge-form.html',
})
export class ThematicChallengeForm {
  readonly initial = input<ThematicChallengeFormValue | null>(null);
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  // The page uploads the picked image and passes its address back here.
  readonly uploadedImage = input<string | null>(null);
  readonly imagePending = input(false);
  readonly imageError = input<string | null>(null);

  readonly save = output<CreateThematicChallengeDto>();
  readonly imageSend = output<File>();
  // Raised when the administrator removes the image, so the page forgets the uploaded address.
  readonly imageRemove = output<void>();

  protected readonly form = form(
    signal({
      name: '',
      description: '',
      placeKind: 'City' as PlaceKind,
      placeName: '',
      experienceGained: 1,
    }),
    (path) => {
      required(path.name, { message: 'Name is required.' });
      required(path.placeName, { message: 'Place is required.' });
      required(path.experienceGained, { message: 'XP is required.' });
      min(path.experienceGained, 1, { message: 'XP must be at least 1.' });
    },
  );

  // The image file picked but not uploaded yet.
  protected readonly selectedImage = signal<File | null>(null);
  // The image the thematic challenge already had when the edit page opened.
  private readonly savedImage = signal<string | null>(null);

  // A newly uploaded image replaces the saved one.
  protected readonly image = computed(() => this.uploadedImage() ?? this.savedImage());

  private prefilled = false;

  constructor() {
    effect(() => {
      // Seed the form once with the values the edit page passes in.
      const initial = this.initial();
      if (initial && !this.prefilled) {
        this.prefilled = true;
        this.form().reset({
          name: initial.name,
          description: initial.description ?? '',
          placeKind: initial.placeKind,
          placeName: initial.placeName,
          experienceGained: initial.experienceGained,
        });
        this.savedImage.set(initial.image);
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

  protected removeImage(): void {
    this.savedImage.set(null);
    this.imageRemove.emit();
  }

  protected submitForm(event: Event): void {
    event.preventDefault();
    // An empty description is no description.
    const description = this.form.description().value();
    this.save.emit({
      name: this.form.name().value(),
      description: description === '' ? null : description,
      placeKind: this.form.placeKind().value(),
      placeName: this.form.placeName().value(),
      experienceGained: this.form.experienceGained().value(),
      image: this.image(),
    });
  }
}
