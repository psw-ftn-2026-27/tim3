import { Component, computed, input, output } from '@angular/core';
import { FieldTree, FormField } from '@angular/forms/signals';
import { CalendarParcelDto, PuzzleKind } from '../../api/social-api-types';

const KIND_LABELS: Record<PuzzleKind, string> = {
  Question: 'Question',
  ForeignLanguageMessage: 'Message in a foreign language',
  ScrambledLetters: 'Scrambled letters',
  Riddle: 'Riddle',
};

// The puzzle of the opened gift, under the gifts of the advent calendar card (ClubOuting): its
// kind and text, the answer field, and the celebration of a correct answer. The club page owns
// the answer form and sends the answer.
@Component({
  selector: 'app-parcel-puzzle',
  imports: [FormField],
  templateUrl: './parcel-puzzle.html',
  styleUrl: './parcel-puzzle.scss',
})
export class ParcelPuzzle {
  // The opened gift.
  readonly parcel = input.required<CalendarParcelDto>();
  readonly canSolve = input(false);
  readonly answer = input.required<FieldTree<string>>();
  // The outcome of the last answer: true shows the celebration, false asks to try again.
  readonly answerCorrect = input<boolean | null>(null);
  readonly pending = input(false);
  readonly answerError = input<string | null>(null);
  readonly submitAnswer = output<Event>();

  // The twelve pieces of confetti of the celebration fly off around the circle, 30 degrees apart.
  protected readonly confettiAngles = Array.from({ length: 12 }, (_, index) => index * 30);

  // An empty answer, or one of spaces only, is not sent.
  protected readonly isAnswerBlank = computed(() => this.answer()().value().trim() === '');

  // "Mon 28 Dec"
  protected dayLabel(day: string): string {
    return new Date(day).toLocaleDateString('en-GB', {
      weekday: 'short',
      day: 'numeric',
      month: 'short',
      timeZone: 'UTC',
    });
  }

  protected kindLabel(kind: PuzzleKind | null): string {
    return kind === null ? 'Puzzle' : KIND_LABELS[kind];
  }

  // Scrambled letters are shown one tile per letter; a space leaves a gap between the words.
  protected letters(text: string): string[] {
    return text.trim().split('');
  }
}
