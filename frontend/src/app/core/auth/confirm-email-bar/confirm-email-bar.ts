import { Component, inject, signal } from '@angular/core';
import { serverMessage } from '../../../shared/util/server-message';
import { Account } from '../account';

// The bar above every page while the user's address is not confirmed. App shows and removes it, so
// its messages never stay for the next user.
@Component({
  selector: 'app-confirm-email-bar',
  styleUrl: './confirm-email-bar.scss',
  templateUrl: './confirm-email-bar.html',
})
export class ConfirmEmailBar {
  private readonly account = inject(Account);

  protected readonly pending = signal(false);
  protected readonly sent = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async resend(): Promise<void> {
    this.pending.set(true);
    this.sent.set(false);
    this.error.set(null);
    try {
      await this.account.resendConfirmation();
      this.sent.set(true);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'The link was not sent. Please try again.'));
    } finally {
      this.pending.set(false);
    }
  }
}
