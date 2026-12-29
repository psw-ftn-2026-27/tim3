import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { AccountSummaryDto } from '../../../shared/api/identity';
import { PageResult } from '../../../shared/api/page-result';

const PAGE_SIZE = 20;

// Where the administrator finds an account and sees whether it is banned. The bans themselves are
// decided on the page of the account.
@Component({
  imports: [FormField, RouterLink],
  selector: 'app-account-list',
  styleUrl: './account-list.scss',
  templateUrl: './account-list.html',
})
export class AccountList {
  protected readonly form = form(signal({ text: '' }));

  // What the list shows; the typed text counts only after Search.
  private readonly searchedText = signal('');
  protected readonly page = signal(1);

  protected readonly accounts = httpResource<PageResult<AccountSummaryDto>>(() => ({
    url: '/api/identity/accounts',
    params: { text: this.searchedText(), page: this.page(), pageSize: PAGE_SIZE },
  }));

  protected readonly accountsErrorStatus = computed(() => {
    const failure = this.accounts.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly lastPage = computed(() =>
    this.accounts.hasValue() ? Math.ceil(this.accounts.value().totalCount / PAGE_SIZE) : 0,
  );

  protected search(event: Event): void {
    event.preventDefault();
    this.show(this.form.text().value().trim());
  }

  protected clearSearch(): void {
    this.form().reset({ text: '' });
    this.show('');
  }

  protected banEnd(account: AccountSummaryDto): string {
    if (!account.isBanned) {
      return '—';
    }
    return account.bannedUntil === null
      ? 'Permanently'
      : new Date(account.bannedUntil).toLocaleString('en', {
          dateStyle: 'medium',
          timeStyle: 'short',
        });
  }

  private show(text: string): void {
    this.page.set(1);
    this.searchedText.set(text);
  }
}
