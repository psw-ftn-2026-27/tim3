import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../shared/util/server-message';
import { Account } from '../account';
import { Auth } from '../auth';

// Opened from the link in the message. The address is confirmed on a click, not on opening, because
// some mail programs open links on their own and would use up the link.
@Component({
  imports: [RouterLink],
  selector: 'app-confirm-email',
  styleUrl: './confirm-email.scss',
  templateUrl: './confirm-email.html',
})
export class ConfirmEmail {
  private readonly account = inject(Account);
  protected readonly auth = inject(Auth);

  // From the ?userId= and &token= of the link; undefined when the link was cut short.
  readonly userId = input<string>();
  readonly token = input<string>();

  protected readonly complete = computed(() => !!this.userId() && !!this.token());
  protected readonly pending = signal(false);
  protected readonly confirmed = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async confirm(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.account.confirmEmail(this.userId() ?? '', this.token() ?? '');
      this.confirmed.set(true);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Your address was not confirmed. Please try again.'));
    } finally {
      this.pending.set(false);
    }
  }
}
