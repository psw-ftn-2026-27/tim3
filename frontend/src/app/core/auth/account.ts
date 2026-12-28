import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, computed, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Auth } from './auth';

interface AccountDto {
  email: string;
  emailConfirmed: boolean;
}

// The account behind the current login: whether its address is confirmed, and the commands for the
// address and the password. The login token does not say whether the address is confirmed, because
// it would keep the old answer after the user opens the link, so the server is asked.
@Injectable({ providedIn: 'root' })
export class Account {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(Auth);

  // Depends on the user, not on isLoggedIn(), so a new login asks again even without a logout first.
  private readonly account = httpResource<AccountDto>(() =>
    this.auth.user() === null ? undefined : '/api/identity/account',
  );

  private readonly confirmed = computed(
    () => this.account.hasValue() && this.account.value().emailConfirmed,
  );

  // False also while the answer is not known, so nobody is warned without a reason.
  readonly waitsForConfirmation = computed(() => this.account.hasValue() && !this.confirmed());

  // The link may have been opened in another tab, or the last answer may have failed, so App asks
  // again on every page change until the address is known to be confirmed.
  recheck(): void {
    if (!this.confirmed()) {
      this.account.reload();
    }
  }

  async confirmEmail(userId: string, token: string): Promise<void> {
    await firstValueFrom(this.http.post('/api/identity/confirm-email', { userId, token }));
    this.account.reload();
  }

  async resendConfirmation(): Promise<void> {
    await firstValueFrom(this.http.post('/api/identity/resend-confirmation', null));
  }

  async requestPasswordReset(email: string): Promise<void> {
    await firstValueFrom(this.http.post('/api/identity/forgot-password', { email }));
  }

  async resetPassword(userId: string, token: string, newPassword: string): Promise<void> {
    await firstValueFrom(
      this.http.post('/api/identity/reset-password', { userId, token, newPassword }),
    );
  }

  async changePassword(currentPassword: string, newPassword: string): Promise<void> {
    await firstValueFrom(
      this.http.post('/api/identity/change-password', { currentPassword, newPassword }),
    );
  }
}
