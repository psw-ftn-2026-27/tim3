import { Component, input, output } from '@angular/core';
import { LocationChallengeConquestDto, QuizConquestDto } from '../../api/games-api-types';

@Component({
  selector: 'app-conquest-section',
  styleUrl: './conquest-section.scss',
  templateUrl: './conquest-section.html',
})
export class ConquestSection {
  // Null while it is loading and when it could not load.
  readonly conquest = input.required<QuizConquestDto | LocationChallengeConquestDto | null>();
  readonly loading = input(false);
  // False only for a quiz without a location; a location challenge always has one.
  readonly hasLocation = input(true);
  readonly inChain = input(false);
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  readonly use = output<void>();
  readonly remove = output<void>();
  readonly retry = output<void>();
}
