import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { focusElement } from '../../../../shared/util/focus-element';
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

  // The chain the challenge belongs to; null for one outside a chain.
  protected readonly chainMembership = computed(() =>
    this.challenge.hasValue() ? this.challenge.value().chainMembership : null,
  );

  // A challenge in a chain is not in the list of challenges, so the page returns to the chain's owner.
  private returnPath(): string[] {
    const chain = this.chainMembership();
    if (chain === null) {
      return ['/games/challenges'];
    }
    return chain.kind === 'Competition'
      ? ['/games/competitions', chain.chainId, 'edit']
      : ['/games/thematic-challenges', chain.chainId, 'edit'];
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
      if (this.chainMembership()?.kind === 'Competition') {
        focusElement('save-error');
      }
    } finally {
      this.pending.set(false);
    }
  }
}
