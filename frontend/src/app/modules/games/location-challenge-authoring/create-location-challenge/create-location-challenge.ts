import { Component, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { serverMessage } from '../../../../shared/util/server-message';
import { UpdateLocationChallengeDto } from '../../api/games-api-types';
import { LocationChallengeAuthoring } from '../location-challenge-authoring';
import { LocationChallengeForm } from '../location-challenge-form/location-challenge-form';

@Component({
  imports: [LocationChallengeForm, RouterLink],
  selector: 'app-create-location-challenge',
  styleUrl: './create-location-challenge.scss',
  templateUrl: './create-location-challenge.html',
})
export class CreateLocationChallenge {
  private readonly locationChallengeAuthoring = inject(LocationChallengeAuthoring);
  private readonly imageUploading = inject(ImageUploading);
  private readonly router = inject(Router);

  // Set only on the page that adds a challenge to a thematic challenge's chain.
  readonly thematicChallengeId = input<string>();

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // The photo of the point the form is adding.
  protected readonly photoAddress = signal<string | null>(null);
  protected readonly photoPending = signal(false);
  protected readonly photoError = signal<string | null>(null);

  protected async uploadPhoto(file: File): Promise<void> {
    this.photoPending.set(true);
    this.photoError.set(null);
    try {
      const saved = await this.imageUploading.upload(file);
      this.photoAddress.set(saved.address);
    } catch (failure) {
      this.photoError.set(serverMessage(failure, 'Could not upload the photo.'));
    } finally {
      this.photoPending.set(false);
    }
  }

  protected async create(dto: UpdateLocationChallengeDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    const thematicChallengeId = this.thematicChallengeId() ?? null;
    try {
      await this.locationChallengeAuthoring.create({ ...dto, thematicChallengeId });
      // A challenge in a chain is not in the list of challenges, so the page returns to its thematic challenge.
      if (thematicChallengeId === null) {
        await this.router.navigate(['/games/location-challenges']);
      } else {
        await this.router.navigate(['/games/thematic-challenges', thematicChallengeId, 'edit']);
      }
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the challenge.'));
    } finally {
      this.pending.set(false);
    }
  }
}
