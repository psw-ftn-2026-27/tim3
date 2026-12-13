import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CurrentThematicChallengeToSolveDto } from '../../api/games-api-types';
import { TimeLeft } from '../time-left/time-left';

// One current thematic challenge (weekly or monthly) as the explorer sees it: the image fills the card,
// the name and the time left sit over it, and the card leads to the challenge's circle.
// A solved challenge is grey; without a current challenge the card says so.
@Component({
  imports: [RouterLink, TimeLeft],
  selector: 'app-current-thematic-challenge-to-solve-card',
  styleUrl: './current-thematic-challenge-to-solve-card.scss',
  templateUrl: './current-thematic-challenge-to-solve-card.html',
})
export class CurrentThematicChallengeToSolveCard {
  readonly heading = input.required<string>();
  readonly challenge = input<CurrentThematicChallengeToSolveDto | null>(null);
}
