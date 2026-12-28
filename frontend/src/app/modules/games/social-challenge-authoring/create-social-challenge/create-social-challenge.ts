import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { ChainMembershipDto, UpdateSocialChallengeDto } from '../../api/games-api-types';
import { SocialChallengeAuthoring } from '../social-challenge-authoring';
import { SocialChallengeForm } from '../social-challenge-form/social-challenge-form';

@Component({
  imports: [SocialChallengeForm, RouterLink],
  selector: 'app-create-social-challenge',
  styleUrl: './create-social-challenge.scss',
  templateUrl: './create-social-challenge.html',
})
export class CreateSocialChallenge {
  private readonly socialChallengeAuthoring = inject(SocialChallengeAuthoring);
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

  protected async create(dto: UpdateSocialChallengeDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    const chainMembership = this.chainMembership();
    try {
      await this.socialChallengeAuthoring.create({ ...dto, chainMembership });
      // A challenge in a chain is not in the list of challenges, so the page returns to the chain's owner.
      if (chainMembership === null) {
        await this.router.navigate(['/games/challenges']);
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
