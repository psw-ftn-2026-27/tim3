import { Component, computed, input } from '@angular/core';

// The time left as "1:05:09", or "5:09" in the last hour. Shown in the lobby and in the race.
@Component({
  selector: 'app-countdown',
  styleUrl: './countdown.scss',
  templateUrl: './countdown.html',
})
export class Countdown {
  readonly seconds = input.required<number>();

  protected readonly text = computed(() => {
    const left = this.seconds();
    const hours = Math.floor(left / 3600);
    const minutes = Math.floor((left % 3600) / 60);
    const seconds = String(left % 60).padStart(2, '0');
    return hours > 0
      ? `${hours}:${String(minutes).padStart(2, '0')}:${seconds}`
      : `${minutes}:${seconds}`;
  });
}
