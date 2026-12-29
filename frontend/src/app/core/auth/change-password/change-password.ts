import { Component, inject, signal } from '@angular/core';
import { FormField, form, minLength, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../shared/util/server-message';
import { Account } from '../account';
import { Auth } from '../auth';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-change-password',
  styleUrl: './change-password.scss',
  templateUrl: './change-password.html',
})
export class ChangePassword {
  private readonly account = inject(Account);
  protected readonly auth = inject(Auth);

  protected readonly form = form(signal({ currentPassword: '', newPassword: '' }), (path) => {
    required(path.currentPassword, { message: 'Current password is required.' });
    required(path.newPassword, { message: 'New password is required.' });
    minLength(path.newPassword, 6, { message: 'Password must be at least 6 characters.' });
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.account.changePassword(
        this.form.currentPassword().value(),
        this.form.newPassword().value(),
      );
      // The server ended every session, this one too, so the user logs in with the new password.
      this.auth.endSession('password-changed');
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Your password was not changed. Please try again.'));
    } finally {
      this.pending.set(false);
    }
  }
}
