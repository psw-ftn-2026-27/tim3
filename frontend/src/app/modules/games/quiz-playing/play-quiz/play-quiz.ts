import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PlayQuestionDto, QuizPlayDto } from '../../api/games-api-types';
import { commandFailure, QuizPlaying } from '../quiz-playing';
import {
  QuizQuestion,
  SentAnswer,
  ShownQuestion,
  shownQuestion,
} from '../quiz-question/quiz-question';

@Component({
  imports: [QuizQuestion, RouterLink],
  selector: 'app-play-quiz',
  styleUrl: './play-quiz.scss',
  templateUrl: './play-quiz.html',
})
export class PlayQuiz {
  private readonly quizPlaying = inject(QuizPlaying);

  readonly id = input.required<string>();

  protected readonly play = httpResource<QuizPlayDto>(() => `/api/games/quizzes/${this.id()}/play`);

  protected readonly playErrorStatus = computed(() => {
    const failure = this.play.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The position the explorer has moved to with Next, null until the first Next.
  private readonly reachedPosition = signal<number | null>(null);

  // The question just answered.
  private readonly sent = signal<SentAnswer | null>(null);

  protected readonly shown = computed<ShownQuestion | null>(() => {
    const state = this.play.value();
    return state
      ? shownQuestion(state, this.sent(), this.play.isLoading(), this.reachedPosition())
      : null;
  });

  // The pass is over when the server has no next question and the page has nothing left to show.
  protected readonly finished = computed(
    () => this.play.value()?.currentQuestion === null && this.shown() === null,
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async answer(question: PlayQuestionDto, answerIndex: number): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.quizPlaying.submitAnswer(this.id(), { questionId: question.id, answerIndex });
      this.sent.set({ question, chosenAnswerIndex: answerIndex });
    } catch (error) {
      this.error.set(commandFailure(error));
    } finally {
      this.pending.set(false);
      this.play.reload();
    }
  }

  // Next is the only way to the following question, so the explorer reads each result first.
  protected next(): void {
    const shown = this.shown();
    if (shown === null) {
      return;
    }
    this.sent.set(null);
    this.reachedPosition.set(shown.question.position + 1);
  }
}
