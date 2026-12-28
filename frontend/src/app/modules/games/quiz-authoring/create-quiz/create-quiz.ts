import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, max, min, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { ChainMembershipDto } from '../../api/games-api-types';
import { QuizAuthoring } from '../quiz-authoring';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-create-quiz',
  styleUrl: './create-quiz.scss',
  templateUrl: './create-quiz.html',
})
export class CreateQuiz {
  private readonly quizAuthoring = inject(QuizAuthoring);
  private readonly router = inject(Router);

  // Set only on the page that adds a quiz to a thematic challenge's chain.
  readonly thematicChallengeId = input<string>();
  // Set only on the page that adds a quiz to a competition's chain.
  readonly competitionId = input<string>();

  // The chain the new quiz belongs to; null for one outside a chain.
  protected readonly chainMembership = computed<ChainMembershipDto | null>(() => {
    const thematicChallengeId = this.thematicChallengeId();
    const competitionId = this.competitionId();
    if (thematicChallengeId !== undefined) {
      return { kind: 'ThematicChallenge', chainId: thematicChallengeId };
    }
    return competitionId === undefined ? null : { kind: 'Competition', chainId: competitionId };
  });

  protected readonly form = form(
    signal({ title: '', description: '', experiencePoints: 10 }),
    (path) => {
      required(path.title, { message: 'Title is required.' });
      required(path.experiencePoints, { message: 'Experience points are required.' });
      // A quiz in a competition awards no XP: only the placement there does, so the field is not shown.
      min(path.experiencePoints, () => (this.chainMembership()?.kind === 'Competition' ? 0 : 1), {
        message: 'Experience points must be at least 1.',
      });
      max(path.experiencePoints, 5000, { message: 'Experience points must be at most 5000.' });
    },
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      const id = await this.quizAuthoring.create({
        title: this.form.title().value(),
        description: this.form.description().value(),
        experiencePoints:
          this.chainMembership()?.kind === 'Competition' ? 0 : this.form.experiencePoints().value(),
        chainMembership: this.chainMembership(),
      });
      // A quiz gets its questions on its own page, also when it is in a chain.
      await this.router.navigate(['/games/quizzes', id]);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not create the quiz.'));
      if (this.chainMembership()?.kind === 'Competition') {
        focusElement('save-error');
      }
    } finally {
      this.pending.set(false);
    }
  }
}
