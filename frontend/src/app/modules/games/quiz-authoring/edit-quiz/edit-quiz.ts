import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormField, form, max, min, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { serverMessage } from '../../../../shared/util/server-message';
import { AnswerDto, QuestionDto, QuizDto } from '../../api/games-api-types';
import { QuizAuthoring } from '../quiz-authoring';

const MAX_ANSWERS = 4;

@Component({
  imports: [FormField, LocationMap, RouterLink],
  selector: 'app-edit-quiz',
  styleUrl: './edit-quiz.scss',
  templateUrl: './edit-quiz.html',
})
export class EditQuiz {
  private readonly quizAuthoring = inject(QuizAuthoring);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly quiz = httpResource<QuizDto>(() => `/api/games/quizzes/${this.id()}/edit`);

  protected readonly quizErrorStatus = computed(() => {
    const failure = this.quiz.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // A quiz can be changed only as a draft; any other status shows the page read-only.
  protected readonly isDraft = computed(() => this.quiz.value()?.status === 'Draft');

  protected readonly detailsForm = form(
    signal({ title: '', description: '', experiencePoints: 10 }),
    (path) => {
      required(path.title, { message: 'Title is required.' });
      required(path.experiencePoints, { message: 'Experience points are required.' });
      min(path.experiencePoints, 1, { message: 'Experience points must be at least 1.' });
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
    const location = this.quiz.value()?.location;
    return location ? [location] : [];
  });

  protected readonly questionForm = form(signal(this.questionModel(null)), (path) => {
    required(path.text, { message: 'Question text is required.' });
  });

  // The question being edited, or null while the form adds a new question.
  protected readonly selectedQuestionId = signal<string | null>(null);

  protected readonly pending = signal(false);
  protected readonly detailsError = signal<string | null>(null);
  protected readonly questionError = signal<string | null>(null);
  protected readonly transitionError = signal<string | null>(null);
  // The message for the last successful status transition; the next command clears it.
  protected readonly transitionMessage = signal<string | null>(null);
  // True while the section asking to confirm the deletion is open.
  protected readonly confirmingDelete = signal(false);

  private prefilled = false;

  constructor() {
    effect(() => {
      // Seed the details form once the author's quiz arrives from the server.
      const quiz = this.quiz.value();
      if (quiz && !this.prefilled) {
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
      await this.quizAuthoring.updateDetails(this.id(), {
        title: this.detailsForm.title().value(),
        description: this.detailsForm.description().value(),
        experiencePoints: this.detailsForm.experiencePoints().value(),
        location: this.location(),
      });
      this.quiz.reload();
    } catch (failure) {
      this.detailsError.set(serverMessage(failure, 'Could not save the quiz.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected selectQuestion(question: QuestionDto): void {
    this.questionError.set(null);
    this.selectedQuestionId.set(question.id);
    this.questionForm().reset(this.questionModel(question));
  }

  protected cancelQuestionEdit(): void {
    this.questionError.set(null);
    this.selectedQuestionId.set(null);
    this.questionForm().reset(this.questionModel(null));
  }

  protected async saveQuestion(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.clearMessages();
    const dto = {
      text: this.questionForm.text().value(),
      // An answer field left empty and unmarked is not one of the offered answers.
      answers: this.questionForm
        .answers()
        .value()
        .filter((answer) => answer.text !== '' || answer.isCorrect),
    };
    try {
      const questionId = this.selectedQuestionId();
      if (questionId === null) {
        await this.quizAuthoring.addQuestion(this.id(), dto);
      } else {
        await this.quizAuthoring.updateQuestion(this.id(), questionId, dto);
      }
      this.selectedQuestionId.set(null);
      this.questionForm().reset(this.questionModel(null));
      this.quiz.reload();
    } catch (failure) {
      this.questionError.set(serverMessage(failure, 'Could not save the question.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async removeQuestion(questionId: string): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.quizAuthoring.removeQuestion(this.id(), questionId);
      if (this.selectedQuestionId() === questionId) {
        this.selectedQuestionId.set(null);
        this.questionForm().reset(this.questionModel(null));
      }
      this.quiz.reload();
    } catch (failure) {
      this.questionError.set(serverMessage(failure, 'Could not remove the question.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async publish(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    this.confirmingDelete.set(false);
    try {
      await this.quizAuthoring.publish(this.id());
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
    } catch (failure) {
      this.transitionError.set(serverMessage(failure, 'Could not archive the quiz.'));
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
      const thematicChallengeId = this.quiz.value()?.thematicChallengeId ?? null;
      await this.quizAuthoring.remove(this.id());
      // A deleted quiz has no page to show, so the administrator returns to all quizzes,
      // or to its thematic challenge when the quiz was in a chain.
      if (thematicChallengeId === null) {
        await this.router.navigate(['/games/quizzes']);
      } else {
        await this.router.navigate(['/games/thematic-challenges', thematicChallengeId, 'edit']);
      }
    } catch (failure) {
      this.confirmingDelete.set(false);
      this.transitionError.set(serverMessage(failure, 'Could not delete the quiz.'));
    } finally {
      this.pending.set(false);
    }
  }

  // Every command starts by clearing the messages of the previous one.
  private clearMessages(): void {
    this.detailsError.set(null);
    this.questionError.set(null);
    this.transitionError.set(null);
    this.transitionMessage.set(null);
  }

  // The question form always has four answer fields; unused ones stay empty.
  private questionModel(question: QuestionDto | null): { text: string; answers: AnswerDto[] } {
    const answers: AnswerDto[] = [];
    for (let index = 0; index < MAX_ANSWERS; index++) {
      const answer = question?.answers[index];
      answers.push({ text: answer?.text ?? '', isCorrect: answer?.isCorrect ?? false });
    }
    return { text: question?.text ?? '', answers };
  }
}
