import { Component, computed, input } from '@angular/core';

const MINUTE_MS = 60_000;
const HOUR_MS = 60 * MINUTE_MS;
const DAY_MS = 24 * HOUR_MS;

// The time until a thematic challenge's deadline in its largest whole unit. Shown on the current challenge's
// card and on its circle page.
@Component({
  selector: 'app-time-left',
  styleUrl: './time-left.scss',
  templateUrl: './time-left.html',
})
export class TimeLeft {
  readonly deadline = input.required<string>();

  protected readonly text = computed(() => {
    const left = new Date(this.deadline()).getTime() - Date.now();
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
  });
}
