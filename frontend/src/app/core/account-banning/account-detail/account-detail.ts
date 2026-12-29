import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { AccountDetailsDto, BanAccountDto, BanDuration } from '../../../shared/api/identity';
import { focusElement } from '../../../shared/util/focus-element';
import { serverMessage } from '../../../shared/util/server-message';
import { AccountBanning } from '../account-banning';

const DURATION_NAMES: Record<BanDuration, string> = {
  SevenDays: '7 days',
  ThirtyDays: '30 days',
  Permanent: 'Permanent',
};

const EMPTY_BAN: BanAccountDto = { duration: 'SevenDays', reason: '' };

// One account: whether it is banned, the form that bans it or the button that lifts the ban, and
// every earlier decision about it.
@Component({
  imports: [FormField, RouterLink],
  selector: 'app-account-detail',
  styleUrl: './account-detail.scss',
  templateUrl: './account-detail.html',
})
export class AccountDetail {
  private readonly accountBanning = inject(AccountBanning);

  readonly id = input.required<string>();

  protected readonly account = httpResource<AccountDetailsDto>(
    () => `/api/identity/accounts/${this.id()}`,
  );

  protected readonly accountErrorStatus = computed(() => {
    const failure = this.account.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly form = form(signal<BanAccountDto>(EMPTY_BAN), (path) => {
    validate(path.reason, ({ value }) =>
      value().trim() === '' ? { kind: 'required', message: 'Reason is required.' } : null,
    );
  });

  private readonly running = signal(false);
  // Also while the account loads again, so a command never starts from the old state.
  protected readonly pending = computed(() => this.running() || this.account.isLoading());
  protected readonly error = signal<string | null>(null);

  protected durationName(duration: BanDuration): string {
    return DURATION_NAMES[duration];
  }

  protected when(moment: string): string {
    return new Date(moment).toLocaleString('en', { dateStyle: 'medium', timeStyle: 'short' });
  }

  protected async ban(event: Event): Promise<void> {
    event.preventDefault();
    if (this.pending()) {
      return;
    }
    if (!this.form().valid()) {
      this.form().markAsTouched();
      focusElement('ban-reason');
      return;
    }
    await this.run(async () => {
      await this.accountBanning.ban(this.id(), this.form().value());
      this.form().reset(EMPTY_BAN);
    }, 'Could not ban the account.');
  }

  protected async lift(): Promise<void> {
    await this.run(() => this.accountBanning.lift(this.id()), 'Could not lift the ban.');
  }

  // A rejected command loads the account again too, because it means that the page shows an old
  // state: another administrator has decided, or the ban has ended in the meantime.
  private async run(command: () => Promise<void>, fallback: string): Promise<void> {
    this.running.set(true);
    this.error.set(null);
    try {
      await command();
      this.account.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, fallback));
      if (failure instanceof HttpErrorResponse && failure.status === 400) {
        this.account.reload();
      }
    } finally {
      this.running.set(false);
    }
  }
}
