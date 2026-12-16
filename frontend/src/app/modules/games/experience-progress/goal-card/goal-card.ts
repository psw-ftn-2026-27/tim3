import { Component, computed, input, output } from '@angular/core';
import { EditGoalDto, PersonalGoalDto } from '../../api/games-api-types';
import { GoalEditForm } from '../goal-edit-form/goal-edit-form';

// What the card shows: the goal, the inline edit form, or the inline delete confirmation.
export type GoalCardMode = 'view' | 'edit' | 'delete';

const MINUTE = 60 * 1000;
const HOUR = 60 * MINUTE;
const DAY = 24 * HOUR;

@Component({
  imports: [GoalEditForm],
  selector: 'app-goal-card',
  styleUrl: './goal-card.scss',
  templateUrl: './goal-card.html',
})
export class GoalCard {
  readonly goal = input.required<PersonalGoalDto>();
  readonly mode = input<GoalCardMode>('view');
  readonly pending = input(false);
  // The message of this goal's failed edit or delete, shown in the card.
  readonly error = input<string | null>(null);

  readonly editRequested = output<void>();
  readonly deleteRequested = output<void>();
  readonly save = output<EditGoalDto>();
  readonly deleteConfirmed = output<void>();
  readonly cancelled = output<void>();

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
