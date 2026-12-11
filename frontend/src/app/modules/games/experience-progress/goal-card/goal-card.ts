import { Component, computed, input } from '@angular/core';
import { PersonalGoalDto } from '../../api/games-api-types';

const MINUTE = 60 * 1000;
const HOUR = 60 * MINUTE;
const DAY = 24 * HOUR;

@Component({
  selector: 'app-goal-card',
  styleUrl: './goal-card.scss',
  templateUrl: './goal-card.html',
})
export class GoalCard {
  readonly goal = input.required<PersonalGoalDto>();

  // The time left until the deadline, counted when the card is drawn.
  protected readonly remaining = computed(() => {
    const left = new Date(this.goal().deadline).getTime() - Date.now();
    if (left <= 0) {
      return 'Deadline passed';
    }
    const days = Math.floor(left / DAY);
    const hours = Math.floor((left % DAY) / HOUR);
    const minutes = Math.floor((left % HOUR) / MINUTE);
    if (days > 0) {
      return `${days} d ${hours} h left`;
    }
    if (hours > 0) {
      return `${hours} h ${minutes} min left`;
    }
    return `${minutes} min left`;
  });

  protected readonly deadline = computed(() =>
    new Date(this.goal().deadline).toLocaleString('en-GB'),
  );
}
