import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';

const TOKEN_KEY = 'explorer.token';
// Why the session ended, for the other tabs. Missing after a logout, which needs no message.
const SESSION_END_KEY = 'explorer.session-end';
// A JWT this close to its end is renewed too, because it could expire on the way to the server.
const RENEW_BEFORE_MS = 30_000;
const ROLE_CLAIM = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

export interface User {
  id: string;
  email: string;
  roles: string[];
}

// Why the user has to log in again; the login page shows a message for each.
export type SessionEnd = 'expired' | 'security' | 'ended' | 'password-changed' | 'banned';

interface TokenResponse {
  accessToken: string;
}

function decodePayload(token: string) {
  return JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
}

// By the clock of this computer, which may be wrong; the interceptor covers that case.
export function hasExpired(token: string): boolean {
  try {
    return decodePayload(token).exp * 1000 - RENEW_BEFORE_MS <= Date.now();
  } catch {
    return true;
  }
}

// The reasons the server gives for a rejected refresh are listed in the README of Identity.
function toSessionEnd(rejection: HttpErrorResponse): SessionEnd {
  switch (rejection.error?.reason) {
    // The browser drops an expired cookie, so a late return arrives as a session not found.
    case 'Expired':
    case 'SessionNotFound':
      return 'expired';
    case 'TokenReused':
      return 'security';
    case 'Banned':
      return 'banned';
    default:
      return 'ended';
  }
}

function sameUser(first: User | null, second: User | null): boolean {
  return JSON.stringify(first) === JSON.stringify(second);
}

function decodeUser(token: string | null): User | null {
  if (token === null) {
    return null;
  }
  try {
    const payload = decodePayload(token);
    const claim = payload[ROLE_CLAIM];
    let roles: string[] = [];
    if (typeof claim === 'string') {
      roles = [claim];
    } else if (Array.isArray(claim)) {
      roles = claim;
    }
    return { id: payload.sub, email: payload.email, roles };
  } catch {
    return null;
  }
}

// The current user and the JWT that proves who they are. The JWT lasts 15 minutes; refresh() gets
// a new one with the cookie that only the browser and the server can read. The JWT is kept in
// localStorage, which all tabs share, so a change in one tab reaches the others.
@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly token = signal<string | null>(localStorage.getItem(TOKEN_KEY));
  private refreshing: Promise<string> | null = null;
  private loggingOut = false;

  readonly accessToken = computed(() => this.token());
  // A renewed JWT describes the same user. Without `equal` each renewal would count as a new user,
  // and everything that depends on the user would load again.
  readonly user = computed(() => decodeUser(this.token()), { equal: sameUser });
  readonly isLoggedIn = computed(() => this.user() !== null);

  constructor() {
    // The browser raises this event only in the other tabs, not in the one that made the change.
    window.addEventListener('storage', () => this.followOtherTabs());
  }

  async login(email: string, password: string): Promise<void> {
    await this.authenticate('/api/identity/login', { email, password });
  }

  async register(email: string, password: string): Promise<void> {
    await this.authenticate('/api/identity/register', { email, password });
  }

  // Logs in with the credential that Google gave to the page. The server finds the account of
  // that Google user, or makes a new one.
  async signInWithGoogle(credential: string): Promise<void> {
    await this.authenticate('/api/identity/google-sign-in', { credential });
  }

  // Ends the session on the server and logs the user out in every tab of this browser.
  async logout(): Promise<void> {
    this.loggingOut = true;
    try {
      await firstValueFrom(this.http.post('/api/identity/logout', null));
    } catch {
      // The user asked to leave, so they are logged out here even if the server did not answer.
    } finally {
      this.forget(null);
      this.loggingOut = false;
    }
  }

  // Logs the user out in every tab without asking the server, because the session is already over,
  // and opens the login page, which explains why.
  endSession(reason: SessionEnd): void {
    this.forget(reason);
    this.openLogin(reason);
  }

  // Returns a new JWT in place of the given one. Requests that ask at the same time share one
  // refresh. Fails if there is no new JWT, and then the request that needed it fails too.
  refresh(oldToken: string): Promise<string> {
    this.followOtherTabs();
    if (this.token() !== oldToken) {
      // Already renewed, by another request or another tab, or the session is over.
      return this.replacementFor(oldToken);
    }
    this.refreshing ??= this.renew(oldToken).finally(() => (this.refreshing = null));
    return this.refreshing;
  }

  // For a connection that is not made through HttpClient, so the interceptor cannot renew its JWT.
  async validAccessToken(): Promise<string> {
    const token = this.token();
    if (token === null) {
      return '';
    }
    return hasExpired(token) ? this.refresh(token) : token;
  }

  private async renew(oldToken: string): Promise<string> {
    try {
      const response = await firstValueFrom(
        this.http.post<TokenResponse>('/api/identity/refresh', null),
      );
      this.followOtherTabs();
      // If the session ended or changed while waiting, the answer is not used. The cookie may
      // also already belong to someone who has just logged in from another tab.
      const belongsToUser = decodeUser(response.accessToken)?.id === this.user()?.id;
      if (this.token() === oldToken && belongsToUser) {
        this.remember(response.accessToken);
      }
    } catch (error) {
      this.followOtherTabs();
      if (this.token() === oldToken) {
        // Only a 401 is a rejection. Without a connection the user stays logged in.
        const rejected = error instanceof HttpErrorResponse && error.status === 401;
        if (rejected && !this.loggingOut) {
          this.endSession(toSessionEnd(error));
        }
        throw error;
      }
    }
    return this.replacementFor(oldToken);
  }

  // The current JWT, if it is a newer one of the same user. A request of one user must never be
  // sent in the name of another.
  private async replacementFor(oldToken: string): Promise<string> {
    const token = this.token();
    if (token === null || token === oldToken || decodeUser(oldToken)?.id !== this.user()?.id) {
      throw new HttpErrorResponse({ status: 401, statusText: 'The session is over.' });
    }
    return token;
  }

  // Takes over what another tab wrote to localStorage: a new JWT, a logout, or an ended session.
  private followOtherTabs(): void {
    const stored = localStorage.getItem(TOKEN_KEY);
    if (stored === this.token()) {
      return;
    }
    const previousUser = this.user();
    if (stored !== null && previousUser !== null && previousUser.id !== decodeUser(stored)?.id) {
      // Someone else logged in. The page is loaded from the start, so that nothing of the
      // previous user stays on the screen or in memory.
      this.token.set(null);
      location.assign('/');
      return;
    }

    this.token.set(stored);
    if (stored === null) {
      const reason = localStorage.getItem(SESSION_END_KEY) as SessionEnd | null;
      if (reason === null) {
        void this.router.navigate(['/']);
      } else {
        this.openLogin(reason);
      }
    }
  }

  private openLogin(reason: SessionEnd): void {
    const returnUrl = reason === 'password-changed' ? null : this.returnUrl();
    void this.router.navigate(['/login'], { queryParams: { reason, returnUrl } });
  }

  // The page to open after the next login. While a page is still opening, that is the one the
  // user wants. An address that already carries a returnUrl, such as /register, passes it on.
  private returnUrl(): string | null {
    const navigation = this.router.currentNavigation();
    const url = navigation
      ? (navigation.finalUrl ?? navigation.initialUrl)
      : this.router.parseUrl(this.router.url);
    const onLoginPage = url.root.children['primary']?.segments[0]?.path === 'login';
    return url.queryParams['returnUrl'] ?? (onLoginPage ? null : url.toString());
  }

  private async authenticate(url: string, proof: object): Promise<void> {
    const response = await firstValueFrom(this.http.post<TokenResponse>(url, proof));
    this.remember(response.accessToken);
  }

  private remember(token: string): void {
    localStorage.setItem(TOKEN_KEY, token);
    this.token.set(token);
  }

  // The reason is written first, so the other tabs find it when they see that the JWT is gone.
  private forget(reason: SessionEnd | null): void {
    if (reason === null) {
      localStorage.removeItem(SESSION_END_KEY);
    } else {
      localStorage.setItem(SESSION_END_KEY, reason);
    }
    localStorage.removeItem(TOKEN_KEY);
    this.token.set(null);
  }
}
