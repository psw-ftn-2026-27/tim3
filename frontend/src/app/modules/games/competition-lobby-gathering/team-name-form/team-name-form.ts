import { Component, effect, input, output, signal } from '@angular/core';
import { FormField, form, maxLength, required } from '@angular/forms/signals';
import { TeamNameDto } from '../../api/games-api-types';

// The name of a team, both for making a new one and for renaming.
@Component({
  imports: [FormField],
  selector: 'app-team-name-form',
  styleUrl: './team-name-form.scss',
  templateUrl: './team-name-form.html',
})
export class TeamNameForm {
  // The id of the field, because several of these forms can be open on one page.
  readonly fieldId = input.required<string>();
  readonly initialName = input('');
  readonly submitLabel = input.required<string>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  readonly save = output<TeamNameDto>();
  readonly cancelled = output<void>();

  protected readonly form = form(signal({ name: '' }), (path) => {
    required(path.name, { message: 'Name is required.' });
    maxLength(path.name, 200, { message: 'Name can have at most 200 characters.' });
  });

  private prefilled = false;

  constructor() {
    effect(() => {
      // Seed the form once, so a name changed on the server does not replace what is being typed.
      const name = this.initialName();
      if (!this.prefilled) {
        this.prefilled = true;
        this.form().reset({ name });
      }
    });
  }

  protected submitForm(event: Event): void {
    event.preventDefault();
    if (!this.form().valid()) {
      this.form().markAsTouched();
      return;
    }
    this.save.emit({ name: this.form.name().value() });
  }
}
