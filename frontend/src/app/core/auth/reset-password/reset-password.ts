import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, minLength, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../shared/util/server-message';
import { Account } from '../account';

// Opened from the link in the message.
@Component({
  imports: [FormField, RouterLink],
  selector: 'app-reset-password',
  styleUrl: './reset-password.scss',
  templateUrl: './reset-password.html',
})
export class ResetPassword {
  private readonly account = inject(Account);

  // From the ?userId= and &token= of the link; undefined when the link was cut short.
  readonly userId = input<string>();
  readonly token = input<string>();

  protected readonly form = form(signal({ newPassword: '' }), (path) => {
    required(path.newPassword, { message: 'Password is required.' });
    minLength(path.newPassword, 6, { message: 'Password must be at least 6 characters.' });
  });

  protected readonly complete = computed(() => !!this.userId() && !!this.token());
  protected readonly pending = signal(false);
  protected readonly changed = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.account.resetPassword(
        this.userId() ?? '',
        this.token() ?? '',
        this.form.newPassword().value(),
      );
      this.changed.set(true);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Your password was not changed. Please try again.'));
    } finally {
      this.pending.set(false);
    }
  }
}
