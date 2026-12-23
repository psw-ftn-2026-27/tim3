import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { serverMessage } from '../../../../shared/util/server-message';
import { CreateThematicChallengeDto } from '../../api/games-api-types';
import { ThematicChallengeAuthoring } from '../thematic-challenge-authoring';
import { ThematicChallengeForm } from '../thematic-challenge-form/thematic-challenge-form';

@Component({
  imports: [RouterLink, ThematicChallengeForm],
  selector: 'app-create-thematic-challenge',
  styleUrl: './create-thematic-challenge.scss',
  templateUrl: './create-thematic-challenge.html',
})
export class CreateThematicChallenge {
  private readonly thematicChallengeAuthoring = inject(ThematicChallengeAuthoring);
  private readonly imageUploading = inject(ImageUploading);
  private readonly router = inject(Router);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // The address of the uploaded image; the server stores only the address.
  protected readonly imageAddress = signal<string | null>(null);
  protected readonly imagePending = signal(false);
  protected readonly imageError = signal<string | null>(null);

  protected async uploadImage(file: File): Promise<void> {
    this.imagePending.set(true);
    this.imageError.set(null);
    try {
      const saved = await this.imageUploading.upload(file);
      this.imageAddress.set(saved.address);
    } catch (failure) {
      this.imageError.set(serverMessage(failure, 'Could not upload the image.'));
    } finally {
      this.imagePending.set(false);
    }
  }

  protected async create(dto: CreateThematicChallengeDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.thematicChallengeAuthoring.create(dto);
      await this.router.navigate(['/games/thematic-challenges']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the thematic challenge.'));
    } finally {
      this.pending.set(false);
    }
  }
}
