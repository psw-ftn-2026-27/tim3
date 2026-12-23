import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ChainChallengeDto,
  ThematicChallengeDto,
  UpdateThematicChallengeDto,
} from '../../api/games-api-types';
import { ThematicChallengeAuthoring } from '../thematic-challenge-authoring';
import {
  ThematicChallengeForm,
  ThematicChallengeFormValue,
} from '../thematic-challenge-form/thematic-challenge-form';

@Component({
  imports: [RouterLink, ThematicChallengeForm],
  selector: 'app-edit-thematic-challenge',
  styleUrl: './edit-thematic-challenge.scss',
  templateUrl: './edit-thematic-challenge.html',
})
export class EditThematicChallenge {
  private readonly thematicChallengeAuthoring = inject(ThematicChallengeAuthoring);
  private readonly imageUploading = inject(ImageUploading);

  readonly id = input.required<string>();

  protected readonly challenge = httpResource<ThematicChallengeDto>(
    () => `/api/games/thematic-challenges/${this.id()}`,
  );

  protected readonly challengeErrorStatus = computed(() => {
    const failure = this.challenge.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  // A failed removal from the chain shows above the chain.
  protected readonly chainError = signal<string | null>(null);

  // The challenge whose row asks to confirm the deletion.
  protected readonly confirmingId = signal<string | null>(null);

  // The address of a newly uploaded image; the server stores only the address.
  protected readonly imageAddress = signal<string | null>(null);
  protected readonly imagePending = signal(false);
  protected readonly imageError = signal<string | null>(null);

  protected toFormValue(challenge: ThematicChallengeDto): ThematicChallengeFormValue {
    return {
      name: challenge.name,
      description: challenge.description,
      placeKind: challenge.placeKind,
      placeName: challenge.placeName,
      experienceGained: challenge.experienceGained,
      image: challenge.image,
    };
  }

  // Every type of challenge in the chain is edited on the existing edit page of its type.
  protected editPath(challenge: ChainChallengeDto): string[] {
    switch (challenge.type) {
      case 'Quiz':
        return ['/games/quizzes', challenge.id];
      case 'SocialChallenge':
        return ['/games/challenges', challenge.id, 'edit'];
      case 'LocationChallenge':
        return ['/games/location-challenges', challenge.id, 'edit'];
    }
  }

  protected typeLabel(challenge: ChainChallengeDto): string {
    switch (challenge.type) {
      case 'Quiz':
        return 'Quiz';
      case 'SocialChallenge':
        return 'Social challenge';
      case 'LocationChallenge':
        return 'Location challenge';
    }
  }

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

  protected async update(dto: UpdateThematicChallengeDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.chainError.set(null);
    try {
      await this.thematicChallengeAuthoring.update(this.id(), dto);
      this.challenge.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the thematic challenge.'));
    } finally {
      this.pending.set(false);
    }
  }

  // The question and the button replace each other, so the focus moves to the new one.
  protected askToDelete(challenge: ChainChallengeDto): void {
    this.chainError.set(null);
    this.confirmingId.set(challenge.id);
    focusElement('confirm-delete');
  }

  protected cancelDelete(challenge: ChainChallengeDto): void {
    this.confirmingId.set(null);
    focusElement('delete-' + challenge.id);
  }

  // Removing a challenge from the chain deletes it.
  protected async removeFromChain(challenge: ChainChallengeDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.chainError.set(null);
    try {
      await this.thematicChallengeAuthoring.removeFromChain(challenge);
      this.challenge.reload();
    } catch (failure) {
      this.confirmingId.set(null);
      this.chainError.set(serverMessage(failure, 'Could not delete the challenge.'));
    } finally {
      this.pending.set(false);
    }
  }
}
