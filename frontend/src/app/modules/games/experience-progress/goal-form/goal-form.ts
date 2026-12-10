import { Component, input, output, signal } from '@angular/core';
import { FormField, form, min, required } from '@angular/forms/signals';
import { CreateGoalDto, ExperienceSource, PersonalGoalType } from '../../api/games-api-types';

@Component({
  imports: [FormField],
  selector: 'app-goal-form',
  styleUrl: './goal-form.scss',
  templateUrl: './goal-form.html',
})
export class GoalForm {
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  readonly save = output<CreateGoalDto>();
  readonly cancelled = output<void>();

  protected readonly form = form(
    signal({
      type: 'CollectExperience' as PersonalGoalType,
      challengeType: 'Quiz' as ExperienceSource,
      targetValue: 1,
      deadline: '',
    }),
    (path) => {
      required(path.targetValue, { message: 'Target is required.' });
      min(path.targetValue, 1, { message: 'Target must be at least 1.' });
      required(path.deadline, { message: 'Deadline is required.' });
    },
  );

  protected submitForm(event: Event): void {
    event.preventDefault();
    const type = this.form.type().value();
    this.save.emit({
      type,
      // Only a goal to solve challenges has a kind of challenge.
      challengeType: type === 'SolveChallenges' ? this.form.challengeType().value() : null,
      targetValue: this.form.targetValue().value(),
      // The input gives a local "yyyy-MM-ddTHH:mm"; the server stores the deadline in UTC.
      deadline: new Date(this.form.deadline().value()).toISOString(),
    });
  }
}
