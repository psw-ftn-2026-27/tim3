import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { ChainMembershipDto, UpdateLocationChallengeDto } from '../../api/games-api-types';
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
  // Set only on the page that adds a challenge to a competition's chain.
  readonly competitionId = input<string>();

  // The chain the new challenge belongs to; null for one outside a chain.
  protected readonly chainMembership = computed<ChainMembershipDto | null>(() => {
    const thematicChallengeId = this.thematicChallengeId();
    const competitionId = this.competitionId();
    if (thematicChallengeId !== undefined) {
      return { kind: 'ThematicChallenge', chainId: thematicChallengeId };
    }
    return competitionId === undefined ? null : { kind: 'Competition', chainId: competitionId };
  });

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
    const chainMembership = this.chainMembership();
    try {
      await this.locationChallengeAuthoring.create({ ...dto, chainMembership });
      // A challenge in a chain is not in the list of challenges, so the page returns to the chain's owner.
      if (chainMembership === null) {
        await this.router.navigate(['/games/location-challenges']);
      } else if (chainMembership.kind === 'Competition') {
        await this.router.navigate(['/games/competitions', chainMembership.chainId, 'edit']);
      } else {
        await this.router.navigate(['/games/thematic-challenges', chainMembership.chainId, 'edit']);
      }
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the challenge.'));
      if (this.chainMembership()?.kind === 'Competition') {
        focusElement('save-error');
      }
    } finally {
      this.pending.set(false);
    }
  }
}
