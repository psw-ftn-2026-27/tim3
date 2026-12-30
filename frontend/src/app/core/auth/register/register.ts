import { Component, inject, input, signal } from '@angular/core';
import { FormField, email, form, minLength, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../auth';
import { GoogleButton } from '../google-button/google-button';
import { SignInAttempt } from '../sign-in-attempt';

@Component({
  imports: [FormField, GoogleButton, RouterLink],
  selector: 'app-register',
  styleUrl: './register.scss',
  templateUrl: './register.html',
})
export class Register {
  private readonly auth = inject(Auth);

  // Read from the address: the page to open afterwards.
  readonly returnUrl = input<string>();

  protected readonly form = form(signal({ email: '', password: '' }), (path) => {
    required(path.email, { message: 'Email is required.' });
    email(path.email, { message: 'Enter a valid email address.' });
    required(path.password, { message: 'Password is required.' });
    minLength(path.password, 6, { message: 'Password must be at least 6 characters.' });
  });

  protected readonly attempt = new SignInAttempt(inject(Router));

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    const typed = this.form().value();
    await this.attempt.run(
      () => this.auth.register(typed.email, typed.password),
      this.returnUrl(),
      'Registration failed. Please try again.',
    );
  }

  protected async signInWithGoogle(credential: string): Promise<void> {
    await this.attempt.run(
      () => this.auth.signInWithGoogle(credential),
      this.returnUrl(),
      'Google sign-in failed. Please try again.',
    );
  }
}
