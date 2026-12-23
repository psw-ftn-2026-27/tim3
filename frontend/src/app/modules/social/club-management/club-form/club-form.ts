import { Component, effect, input, output, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { ImageAddressDto } from '../../../../shared/api/image-address-dto';
import { ImagePicker } from '../../../../shared/images/image-picker/image-picker';
import { UpdateClubDto } from '../../api/social-api-types';

// The fields of a club, shared by the pages that create and edit one.
@Component({
  imports: [FormField, ImagePicker],
  selector: 'app-club-form',
  styleUrl: './club-form.scss',
  templateUrl: './club-form.html',
})
export class ClubForm {
  // The club being edited; a new club starts with empty fields.
  readonly initial = input<UpdateClubDto | null>(null);
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  // The page uploads the chosen image and passes its address back here.
  readonly uploadedImage = input<ImageAddressDto | null>(null);
  readonly imagePending = input(false);
  readonly imageError = input<string | null>(null);

  // Create and edit send the same fields, so both pages take this shape.
  readonly save = output<UpdateClubDto>();
  readonly imageSend = output<File>();

  protected readonly form = form(
    signal<UpdateClubDto>({ name: '', description: '', images: [] }),
    (path) => {
      required(path.name, { message: 'Name is required.' });
      required(path.description, { message: 'Description is required.' });
    },
  );

  protected readonly selectedImage = signal<File | null>(null);

  private prefilled = false;
  // The upload already added to the images, so a change of the images does not add it again.
  private addedUpload: ImageAddressDto | null = null;

  constructor() {
    effect(() => {
      // Seed the form once with the club the page passes in.
      const initial = this.initial();
      if (initial !== null && !this.prefilled) {
        this.prefilled = true;
        this.form().reset({ ...initial, images: [...initial.images] });
      }
    });

    effect(() => {
      // Add each uploaded image once; every upload brings a new object, even for the same image.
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

  protected submitForm(event: Event): void {
    event.preventDefault();
    this.save.emit({
      name: this.form.name().value(),
      description: this.form.description().value(),
      images: this.form.images().value(),
    });
  }
}
