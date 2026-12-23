import { Component, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { UpdateSocialChallengeDto } from '../../api/games-api-types';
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

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async create(dto: UpdateSocialChallengeDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    const thematicChallengeId = this.thematicChallengeId() ?? null;
    try {
      await this.socialChallengeAuthoring.create({ ...dto, thematicChallengeId });
      // A challenge in a chain is not in the list of challenges, so the page returns to its thematic challenge.
      if (thematicChallengeId === null) {
        await this.router.navigate(['/games/challenges']);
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
