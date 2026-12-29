import { Component, inject, input, signal } from '@angular/core';
import { FormField, email, form, minLength, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../shared/util/server-message';
import { Auth } from '../auth';
import { GoogleButton } from '../google-button/google-button';
import { returnAddress } from '../return-url';
import { banMessage, needsNewPassword } from '../sign-in-failure';

@Component({
  imports: [FormField, GoogleButton, RouterLink],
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
  // Adds the link to a new password to the error.
  protected readonly newPasswordNeeded = signal(false);

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    const typed = this.form().value();
    await this.enter(
      () => this.auth.login(typed.email, typed.password),
      'Login failed. Please try again.',
    );
  }

  protected async signInWithGoogle(credential: string): Promise<void> {
    await this.enter(
      () => this.auth.signInWithGoogle(credential),
      'Google sign-in failed. Please try again.',
    );
  }

  // Runs the command, then opens the page the user came from or shows why the command failed.
  private async enter(command: () => Promise<void>, fallback: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.newPasswordNeeded.set(false);
    try {
      await command();
      await this.router.navigateByUrl(returnAddress(this.returnUrl()));
    } catch (failure) {
      this.error.set(banMessage(failure) ?? serverMessage(failure, fallback));
      this.newPasswordNeeded.set(needsNewPassword(failure));
    } finally {
      this.pending.set(false);
    }
  }
}
