import { Component, input } from '@angular/core';
import { CurrentThematicChallengeDto } from '../../api/games-api-types';

// One current thematic challenge (weekly or monthly) as a card: the image fills it and the name sits over it,
// or a grey card when there is no current challenge of that kind.
@Component({
  selector: 'app-current-thematic-challenge-card',
  styleUrl: './current-thematic-challenge-card.scss',
  templateUrl: './current-thematic-challenge-card.html',
})
export class CurrentThematicChallengeCard {
  readonly heading = input.required<string>();
  readonly challenge = input<CurrentThematicChallengeDto | null>(null);
}
