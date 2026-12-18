import { Component, effect, input, output, signal } from '@angular/core';
import { FormField, form, min, required } from '@angular/forms/signals';
import { EditGoalDto, PersonalGoalDto } from '../../api/games-api-types';

@Component({
  imports: [FormField],
  selector: 'app-goal-edit-form',
  styleUrl: './goal-edit-form.scss',
  templateUrl: './goal-edit-form.html',
})
export class GoalEditForm {
  readonly goal = input.required<PersonalGoalDto>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  readonly save = output<EditGoalDto>();
  readonly cancelled = output<void>();

  protected readonly form = form(
    signal({ targetValue: 1, deadline: '' }),
    (path) => {
      required(path.targetValue, { message: 'Target is required.' });
      min(path.targetValue, 1, { message: 'Target must be at least 1.' });
      required(path.deadline, { message: 'Deadline is required.' });
    },
  );

  private prefilled = false;

  constructor() {
    effect(() => {
      // Seed the form once with the goal's current target and deadline.
      const goal = this.goal();
      if (!this.prefilled) {
        this.prefilled = true;
        this.form().reset({ targetValue: goal.targetValue, deadline: toLocalInput(goal.deadline) });
      }
    });
  }

  protected submitForm(event: Event): void {
    event.preventDefault();
    this.save.emit({
      targetValue: this.form.targetValue().value(),
      // The input gives a local "yyyy-MM-ddTHH:mm"; the server stores the deadline in UTC.
      deadline: new Date(this.form.deadline().value()).toISOString(),
    });
  }
}

// The server sends the deadline in UTC; the input shows it as a local "yyyy-MM-ddTHH:mm".
function toLocalInput(iso: string): string {
  const date = new Date(iso);
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60 * 1000);
  return local.toISOString().slice(0, 16);
}
