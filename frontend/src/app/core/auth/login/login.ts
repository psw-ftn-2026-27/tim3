import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { FormField, email, form, minLength, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { BannedProblemDetails } from '../../../shared/api/identity';
import { serverMessage } from '../../../shared/util/server-message';
import { Auth } from '../auth';
import { returnAddress } from '../return-url';

// The server tells the reason and the end of a ban only after the right password.
function banMessage(failure: unknown): string | null {
  if (!(failure instanceof HttpErrorResponse) || failure.error?.reason !== 'Banned') {
    return null;
  }
  const ban = failure.error as BannedProblemDetails;
  const end =
    ban.bannedUntil === null
      ? 'permanently'
      : 'until ' +
        new Date(ban.bannedUntil).toLocaleString('en', { dateStyle: 'medium', timeStyle: 'short' });
  return `This account is banned ${end}. Reason: ${ban.banReason}`;
}

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-login',
  styleUrl: './login.scss',
  templateUrl: './login.html',
})
export class Login {
  private readonly auth = inject(Auth);
  private readonly router = inject(Router);

  // Read from the address: the page to open afterwards.
  readonly returnUrl = input<string>();
  // Read from the address: why the user was logged out. Anyone can write that part of a link, so
  // the page has its own text for every reason it knows and shows nothing for any other value.
  readonly reason = input<string>();

  protected readonly form = form(signal({ email: '', password: '' }), (path) => {
    required(path.email, { message: 'Email is required.' });
    email(path.email, { message: 'Enter a valid email address.' });
    required(path.password, { message: 'Password is required.' });
    minLength(path.password, 6, { message: 'Password must be at least 6 characters.' });
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.auth.login(this.form.email().value(), this.form.password().value());
      await this.router.navigateByUrl(returnAddress(this.returnUrl()));
    } catch (failure) {
      this.error.set(
        banMessage(failure) ?? serverMessage(failure, 'Login failed. Please try again.'),
      );
    } finally {
      this.pending.set(false);
    }
  }
}
