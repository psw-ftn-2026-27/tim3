import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CurrentThematicChallengeToSolveDto } from '../../api/games-api-types';

const MINUTE_MS = 60_000;
const HOUR_MS = 60 * MINUTE_MS;
const DAY_MS = 24 * HOUR_MS;

// The time until a deadline in its largest whole unit. The circle page shows it as well, so it imports it from here.
export function timeLeft(deadline: string): string {
  const left = new Date(deadline).getTime() - Date.now();
  if (left <= 0) {
    return 'Time is up';
  }
  if (left >= DAY_MS) {
    const days = Math.floor(left / DAY_MS);
    return `${days} ${days === 1 ? 'day' : 'days'} left`;
  }
  if (left >= HOUR_MS) {
    const hours = Math.floor(left / HOUR_MS);
    return `${hours} ${hours === 1 ? 'hour' : 'hours'} left`;
  }
  const minutes = Math.max(1, Math.floor(left / MINUTE_MS));
  return `${minutes} ${minutes === 1 ? 'minute' : 'minutes'} left`;
}

// One current thematic challenge (weekly or monthly) as the explorer sees it: the image fills the card,
// the name and the time left sit over it, and the card leads to the challenge's circle.
// A solved challenge is grey; without a current challenge the card says so.
@Component({
  imports: [RouterLink],
  selector: 'app-current-thematic-challenge-to-solve-card',
  styleUrl: './current-thematic-challenge-to-solve-card.scss',
  templateUrl: './current-thematic-challenge-to-solve-card.html',
})
export class CurrentThematicChallengeToSolveCard {
  readonly heading = input.required<string>();
  readonly challenge = input<CurrentThematicChallengeToSolveDto | null>(null);

  protected readonly timeLeft = computed(() => {
    const challenge = this.challenge();
    return challenge === null ? '' : timeLeft(challenge.deadline);
  });
}
