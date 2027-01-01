import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  LocationChallengeConquestDto,
  LocationChallengeDto,
  UpdateLocationChallengeDto,
} from '../../api/games-api-types';
import { ConquestSection } from '../../conquest-challenge-authoring/conquest-section/conquest-section';
import { LocationChallengeAuthoring } from '../location-challenge-authoring';
import {
  LocationChallengeForm,
  LocationChallengeFormValue,
} from '../location-challenge-form/location-challenge-form';

@Component({
  imports: [RouterLink, ConquestSection, LocationChallengeForm],
  selector: 'app-edit-location-challenge',
  styleUrl: './edit-location-challenge.scss',
  templateUrl: './edit-location-challenge.html',
})
export class EditLocationChallenge {
  private readonly locationChallengeAuthoring = inject(LocationChallengeAuthoring);
  private readonly imageUploading = inject(ImageUploading);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly challenge = httpResource<LocationChallengeDto>(
    () => `/api/games/location-challenges/${this.id()}`,
  );

  protected readonly challengeErrorStatus = computed(() => {
    const failure = this.challenge.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly conquest = httpResource<LocationChallengeConquestDto>(
    () => `/api/games/conquest/location-challenges/${this.id()}`,
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly conquestError = signal<string | null>(null);

  // The photo of the point the form is adding.
  protected readonly photoAddress = signal<string | null>(null);
  protected readonly photoPending = signal(false);
  protected readonly photoError = signal<string | null>(null);

  // Deleting cannot be undone, so the page first asks for confirmation.
  protected readonly confirmingDelete = signal(false);
  protected readonly deleteError = signal<string | null>(null);

  // The chain the challenge belongs to; null for one outside a chain.
  protected readonly chainMembership = computed(() =>
    this.challenge.hasValue() ? this.challenge.value().chainMembership : null,
  );

  // A challenge in a chain is not in the list of challenges, so the page returns to the chain's owner.
  private returnPath(): string[] {
    const chain = this.chainMembership();
    if (chain === null) {
      return ['/games/location-challenges'];
    }
    return chain.kind === 'Competition'
      ? ['/games/competitions', chain.chainId, 'edit']
      : ['/games/thematic-challenges', chain.chainId, 'edit'];
  }

  protected toFormValue(challenge: LocationChallengeDto): LocationChallengeFormValue {
    return {
      name: challenge.name,
      experienceGained: challenge.experienceGained,
      startLocation: { latitude: challenge.startLatitude, longitude: challenge.startLongitude },
      hiddenPoints: challenge.hiddenPoints.map((point) => ({
        photo: point.photo,
        latitude: point.latitude,
        longitude: point.longitude,
      })),
    };
  }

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

  protected async update(dto: UpdateLocationChallengeDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.locationChallengeAuthoring.update(this.id(), dto);
      await this.router.navigate(this.returnPath());
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the challenge.'));
      if (this.chainMembership()?.kind === 'Competition') {
        focusElement('save-error');
      }
    } finally {
      this.pending.set(false);
    }
  }

  protected async useForConquest(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.locationChallengeAuthoring.useForConquest(this.id());
      this.conquest.reload();
    } catch (failure) {
      this.conquestError.set(serverMessage(failure, 'Could not use the challenge for conquest.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async removeFromConquest(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.locationChallengeAuthoring.removeFromConquest(this.id());
      this.conquest.reload();
    } catch (failure) {
      this.conquestError.set(
        serverMessage(failure, 'Could not remove the challenge from conquest.'),
      );
    } finally {
      this.pending.set(false);
    }
  }

  protected askToDelete(): void {
    this.deleteError.set(null);
    this.confirmingDelete.set(true);
  }

  protected async confirmDelete(): Promise<void> {
    this.confirmingDelete.set(false);
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.locationChallengeAuthoring.delete(this.id());
      await this.router.navigate(this.returnPath());
    } catch (failure) {
      this.deleteError.set(serverMessage(failure, 'Could not delete the challenge.'));
      if (this.chainMembership()?.kind === 'Competition') {
        focusElement('delete-error');
      }
    } finally {
      this.pending.set(false);
    }
  }

  // Every command starts by clearing the messages of the previous one.
  private clearMessages(): void {
    this.error.set(null);
    this.deleteError.set(null);
    this.conquestError.set(null);
  }
}
