import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormField, form, max, min, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Analytics } from '../../../../shared/analytics/analytics';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { AnswerDto, QuizConquestDto, QuizDto } from '../../api/games-api-types';
import { ConquestSection } from '../../conquest-challenge-authoring/conquest-section/conquest-section';
import { QuestionForm } from '../question-form/question-form';
import { QuizAuthoring } from '../quiz-authoring';

@Component({
  imports: [ConquestSection, FormField, LocationMap, QuestionForm, RouterLink],
  selector: 'app-edit-quiz',
  styleUrl: './edit-quiz.scss',
  templateUrl: './edit-quiz.html',
})
export class EditQuiz {
  private readonly quizAuthoring = inject(QuizAuthoring);
  private readonly router = inject(Router);
  private readonly analytics = inject(Analytics);

  readonly id = input.required<string>();

  protected readonly quiz = httpResource<QuizDto>(() => `/api/games/quizzes/${this.id()}/edit`);

  protected readonly quizErrorStatus = computed(() => {
    const failure = this.quiz.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly conquest = httpResource<QuizConquestDto>(
    () => `/api/games/conquest/quizzes/${this.id()}`,
  );

  // The chain the quiz belongs to; null for one outside a chain.
  protected readonly chainMembership = computed(() =>
    this.quiz.hasValue() ? this.quiz.value().chainMembership : null,
  );

  // A quiz can be changed only as a draft; any other status shows the page read-only.
  protected readonly isDraft = computed(
    () => this.quiz.hasValue() && this.quiz.value().status === 'Draft',
  );

  protected readonly detailsForm = form(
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

  // The location picked on the map of the details form; nothing is sent until Save.
  protected readonly location = signal<MapLocation | null>(null);
  protected readonly locations = computed<MapLocation[]>(() => {
    const location = this.location();
    return location === null ? [] : [location];
  });

  // The saved location, shown read-only when the quiz is not a draft.
  protected readonly savedLocations = computed<MapLocation[]>(() => {
    const location = this.quiz.hasValue() ? this.quiz.value().location : null;
    return location ? [location] : [];
  });

  // The id of the question whose form is open, 'new' while adding one, or null while none is open.
  protected readonly openQuestion = signal<string | null>(null);

  protected readonly pending = signal(false);
  protected readonly detailsError = signal<string | null>(null);
  protected readonly questionError = signal<string | null>(null);
  // A failed removal shows in the row of its question.
  protected readonly removeError = signal<{ questionId: string; message: string } | null>(null);
  protected readonly transitionError = signal<string | null>(null);
  protected readonly conquestError = signal<string | null>(null);
  // The message for the last successful status transition; the next command clears it.
  protected readonly transitionMessage = signal<string | null>(null);
  // True while the section asking to confirm the deletion is open.
  protected readonly confirmingDelete = signal(false);

  private prefilled = false;

  constructor() {
    effect(() => {
      // Seed the details form once the author's quiz arrives from the server.
      // The value of a failed request cannot be read, so hasValue() is asked first.
      const quiz = this.quiz.hasValue() ? this.quiz.value() : null;
      if (quiz !== null && !this.prefilled) {
        this.prefilled = true;
        this.detailsForm().reset({
          title: quiz.title,
          description: quiz.description,
          experiencePoints: quiz.experiencePoints,
        });
        this.location.set(quiz.location);
      }
    });
  }

  protected async saveDetails(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.sendDetails();
      this.quiz.reload();
    } catch (failure) {
      this.detailsError.set(serverMessage(failure, 'Could not save the quiz.'));
      this.bringToMessage('save-error');
    } finally {
      this.pending.set(false);
    }
  }

  private async sendDetails(): Promise<void> {
    await this.quizAuthoring.updateDetails(this.id(), {
      title: this.detailsForm.title().value(),
      description: this.detailsForm.description().value(),
      experiencePoints:
        this.chainMembership()?.kind === 'Competition'
          ? 0
          : this.detailsForm.experiencePoints().value(),
      location: this.location(),
    });
    // The saved location may now be in another neighbourhood.
    this.conquest.reload();
  }

  protected openQuestionForm(questionId: string): void {
    this.clearMessages();
    this.openQuestion.set(questionId);
    focusElement('question-text');
  }

  protected closeQuestion(): void {
    this.questionError.set(null);
    this.openQuestion.set(null);
  }

  protected async saveQuestion(dto: { text: string; answers: AnswerDto[] }): Promise<void> {
    const questionId = this.openQuestion();
    if (questionId === null) {
      return;
    }
    this.pending.set(true);
    this.clearMessages();
    try {
      if (questionId === 'new') {
        await this.quizAuthoring.addQuestion(this.id(), dto);
      } else {
        await this.quizAuthoring.updateQuestion(this.id(), questionId, dto);
      }
      this.openQuestion.set(null);
      this.quiz.reload();
    } catch (failure) {
      this.questionError.set(serverMessage(failure, 'Could not save the question.'));
      this.bringToMessage('question-error');
    } finally {
      this.pending.set(false);
    }
  }

  protected async removeQuestion(questionId: string): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.quizAuthoring.removeQuestion(this.id(), questionId);
      this.quiz.reload();
    } catch (failure) {
      this.removeError.set({
        questionId,
        message: serverMessage(failure, 'Could not remove the question.'),
      });
      this.bringToMessage('remove-error');
    } finally {
      this.pending.set(false);
    }
  }

  // A published quiz can no longer be changed, so publishing a draft first saves its details. An
  // unfinished question is the administrator's to save or cancel.
  protected async publish(): Promise<void> {
    this.clearMessages();
    this.confirmingDelete.set(false);
    if (this.isDraft() && !this.detailsForm().valid()) {
      this.detailsForm().markAsTouched();
      this.transitionError.set('Correct the quiz details before publishing.');
      focusElement(this.detailsForm.title().valid() ? 'experience-points' : 'title');
      return;
    }
    if (this.isDraft() && this.openQuestion() !== null) {
      this.questionError.set('Save or cancel this question before publishing the quiz.');
      focusElement('question-text');
      return;
    }
    // Only a draft or a retired quiz can be published, so any other one is published again.
    const publication = this.isDraft() ? 'first' : 'repeated';
    this.pending.set(true);
    try {
      if (this.isDraft()) {
        await this.sendDetails();
      }
      await this.quizAuthoring.publish(this.id());
      this.analytics.record('quiz_published', { quiz_id: this.id(), publication });
      this.transitionMessage.set('Quiz successfully published.');
      this.quiz.reload();
    } catch (failure) {
      this.transitionError.set(serverMessage(failure, 'Could not publish the quiz.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async retire(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    this.confirmingDelete.set(false);
    try {
      await this.quizAuthoring.retire(this.id());
      this.transitionMessage.set('Quiz successfully retired.');
      this.quiz.reload();
    } catch (failure) {
      this.transitionError.set(serverMessage(failure, 'Could not retire the quiz.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async archive(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    this.confirmingDelete.set(false);
    try {
      await this.quizAuthoring.archive(this.id());
      this.transitionMessage.set('Quiz successfully archived.');
      this.quiz.reload();
      // Archiving also removes the quiz from conquest.
      this.conquest.reload();
    } catch (failure) {
      this.transitionError.set(serverMessage(failure, 'Could not archive the quiz.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async useForConquest(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.quizAuthoring.useForConquest(this.id());
      this.conquest.reload();
    } catch (failure) {
      this.conquestError.set(serverMessage(failure, 'Could not use the quiz for conquest.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async removeFromConquest(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.quizAuthoring.removeFromConquest(this.id());
      this.conquest.reload();
    } catch (failure) {
      this.conquestError.set(serverMessage(failure, 'Could not remove the quiz from conquest.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected startDelete(): void {
    this.transitionError.set(null);
    this.transitionMessage.set(null);
    this.confirmingDelete.set(true);
  }

  protected cancelDelete(): void {
    this.confirmingDelete.set(false);
  }

  protected async remove(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      const chain = this.chainMembership();
      await this.quizAuthoring.remove(this.id());
      // A deleted quiz has no page to show, so the administrator returns to all quizzes,
      // or to the chain's owner when the quiz was in a chain.
      if (chain === null) {
        await this.router.navigate(['/games/quizzes']);
      } else if (chain.kind === 'Competition') {
        await this.router.navigate(['/games/competitions', chain.chainId, 'edit']);
      } else {
        await this.router.navigate(['/games/thematic-challenges', chain.chainId, 'edit']);
      }
    } catch (failure) {
      this.confirmingDelete.set(false);
      this.transitionError.set(serverMessage(failure, 'Could not delete the quiz.'));
      this.bringToMessage('transition-error');
    } finally {
      this.pending.set(false);
    }
  }

  // When the server rejects a change to a quiz of a competition, the page shows its message.
  private bringToMessage(id: string): void {
    if (this.chainMembership()?.kind === 'Competition') {
      focusElement(id);
    }
  }

  // Every command starts by clearing the messages of the previous one.
  private clearMessages(): void {
    this.detailsError.set(null);
    this.questionError.set(null);
    this.removeError.set(null);
    this.transitionError.set(null);
    this.transitionMessage.set(null);
    this.conquestError.set(null);
  }
}
