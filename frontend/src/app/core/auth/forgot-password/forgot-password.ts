import { Component, inject, signal } from '@angular/core';
import { FormField, email, form, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../shared/util/server-message';
import { Account } from '../account';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-forgot-password',
  styleUrl: './forgot-password.scss',
  templateUrl: './forgot-password.html',
})
export class ForgotPassword {
  private readonly account = inject(Account);

  protected readonly form = form(signal({ email: '' }), (path) => {
    required(path.email, { message: 'Email is required.' });
    email(path.email, { message: 'Enter a valid email address.' });
  });

  protected readonly pending = signal(false);
  protected readonly sent = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.account.requestPasswordReset(this.form.email().value());
      this.sent.set(true);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'The request was not sent. Please try again.'));
    } finally {
      this.pending.set(false);
    }
  }
}
