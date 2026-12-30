import { signal } from '@angular/core';
import { Router } from '@angular/router';
import { serverMessage } from '../../shared/util/server-message';
import { returnAddress } from './return-url';
import { banMessage, needsNewPassword } from './sign-in-failure';

// What the login and register pages share: running a command that signs the user in, and what the
// page shows while it runs and after it fails.
export class SignInAttempt {
  private readonly router: Router;

  readonly pending = signal(false);
  readonly error = signal<string | null>(null);
  // Adds the link to a new password to the error.
  readonly newPasswordNeeded = signal(false);

  constructor(router: Router) {
    this.router = router;
  }

  // Runs the command, then opens the page the user came from or shows why the command failed.
  async run(
    command: () => Promise<void>,
    returnUrl: string | undefined,
    fallback: string,
  ): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.newPasswordNeeded.set(false);
    try {
      await command();
      await this.router.navigateByUrl(returnAddress(returnUrl));
    } catch (failure) {
      this.error.set(banMessage(failure) ?? serverMessage(failure, fallback));
      this.newPasswordNeeded.set(needsNewPassword(failure));
    } finally {
      this.pending.set(false);
    }
  }
}
