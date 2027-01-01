import { Component, input, output } from '@angular/core';
import { PlayQuestionDto, QuizPlayDto } from '../../api/games-api-types';

// The answer the explorer has just given. The page keeps it, because the reloaded state already
// carries the next question.
export interface SentAnswer {
  question: PlayQuestionDto;
  chosenAnswerIndex: number;
}

// The one question a page shows. A locked question was answered correctly in an earlier pass;
// an answered one was just answered in this pass and shows its result until the explorer clicks Next.
export type ShownQuestion =
  | { kind: 'open'; question: PlayQuestionDto }
  | { kind: 'locked'; question: PlayQuestionDto; chosenAnswerIndex: number }
  | { kind: 'answered'; question: PlayQuestionDto; chosenAnswerIndex: number; correct: boolean };

// Chooses the question to show, or null when the pass has nothing left to show. The reached position
// is the one the explorer has moved to with Next, null until the first Next.
export function shownQuestion(
  state: QuizPlayDto,
  sent: SentAnswer | null,
  isLoading: boolean,
  reachedPosition: number | null,
): ShownQuestion | null {
  if (sent !== null) {
    // The result is known only once the state has been reloaded after the answer.
    return isLoading
      ? { kind: 'open', question: sent.question }
      : { kind: 'answered', ...sent, correct: state.lastAnswerCorrect === true };
  }

  // Until the first Next, a new pass starts from its first question and a resumed pass from its
  // current question.
  const current = state.currentQuestion;
  const startPosition = state.lastAnswerCorrect === null || current === null ? 1 : current.position;
  const from = reachedPosition ?? startPosition;

  const locked = state.lockedQuestions
    .filter((question) => question.position >= from)
    .sort((first, second) => first.position - second.position)[0];
  if (
    current !== null &&
    current.position >= from &&
    (!locked || current.position < locked.position)
  ) {
    return { kind: 'open', question: current };
  }
  if (locked) {
    return { kind: 'locked', question: locked, chosenAnswerIndex: locked.chosenAnswerIndex };
  }
  return null;
}

// One question of a quiz with its answers. Shown on the quiz page and in a race.
@Component({
  selector: 'app-quiz-question',
  styleUrl: './quiz-question.scss',
  templateUrl: './quiz-question.html',
})
export class QuizQuestion {
  readonly shown = input.required<ShownQuestion>();
  readonly questionCount = input.required<number>();
  readonly pending = input.required<boolean>();

  // The index of the clicked answer.
  readonly answer = output<number>();
  readonly next = output<void>();
}
