import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { SocialChallengeDto, UpdateSocialChallengeDto } from '../../api/games-api-types';
import { SocialChallengeAuthoring } from '../social-challenge-authoring';
import {
  SocialChallengeForm,
  SocialChallengeFormValue,
} from '../social-challenge-form/social-challenge-form';

@Component({
  imports: [RouterLink, SocialChallengeForm],
  selector: 'app-edit-social-challenge',
  styleUrl: './edit-social-challenge.scss',
  templateUrl: './edit-social-challenge.html',
})
export class EditSocialChallenge {
  private readonly socialChallengeAuthoring = inject(SocialChallengeAuthoring);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly challenge = httpResource<SocialChallengeDto>(
    () => `/api/games/social-challenges/${this.id()}`,
  );

  protected readonly challengeErrorStatus = computed(() => {
    const failure = this.challenge.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // A challenge in a chain is not in the list of challenges, so the page returns to its thematic challenge.
  private returnPath(): string[] {
    const thematicChallengeId = this.challenge.value()?.thematicChallengeId ?? null;
    return thematicChallengeId === null
      ? ['/games/challenges']
      : ['/games/thematic-challenges', thematicChallengeId, 'edit'];
  }

  // The server sends times as "HH:mm:ss"; the time inputs take "HH:mm".
  protected toFormValue(challenge: SocialChallengeDto): SocialChallengeFormValue {
    return {
      name: challenge.name,
      activePeriodStart: challenge.activePeriodStart.slice(0, 5),
      activePeriodEnd: challenge.activePeriodEnd.slice(0, 5),
      peopleRequired: challenge.peopleRequired,
      gatheringRadius: challenge.gatheringRadius,
      experienceGained: challenge.experienceGained,
      endMessage: challenge.endMessage,
      location:
        challenge.latitude === null || challenge.longitude === null
          ? null
          : { latitude: challenge.latitude, longitude: challenge.longitude },
    };
  }

  protected async update(dto: UpdateSocialChallengeDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.socialChallengeAuthoring.update(this.id(), dto);
      await this.router.navigate(this.returnPath());
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the challenge.'));
    } finally {
      this.pending.set(false);
    }
  }
}
