import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { Auth, hasExpired } from './auth';

// These start, renew or end a session themselves, so they carry no JWT and never renew one.
const SESSION_ADDRESSES = [
  '/api/identity/login',
  '/api/identity/register',
  '/api/identity/google-sign-in',
  '/api/identity/refresh',
  '/api/identity/logout',
];

function withToken(request: HttpRequest<unknown>, token: string): HttpRequest<unknown> {
  return request.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
}

// Adds the JWT to every request and renews it when needed, so no page has to know that it expires.
// An interceptor must return an Observable, so this is one of the few places with RxJS:
// from() turns the promise of a new JWT into one, and switchMap() then sends the request.
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(Auth);
  const token = auth.accessToken();
  if (token === null || SESSION_ADDRESSES.includes(request.url)) {
    return next(request);
  }

  const sendWithNewToken = () =>
    from(auth.refresh(token)).pipe(switchMap((newToken) => next(withToken(request, newToken))));

  // Renewed before sending, not after a 401: an address open to visitors would accept the request
  // with an expired JWT and silently answer as if nobody were logged in.
  if (hasExpired(token)) {
    return sendWithNewToken();
  }

  // The clock of this computer may be late, so the server can reject a JWT that looks valid here.
  // The request is then repeated once; if that fails too, the page gets the error.
  return next(withToken(request, token)).pipe(
    catchError((error: unknown) =>
      error instanceof HttpErrorResponse && error.status === 401
        ? sendWithNewToken()
        : throwError(() => error),
    ),
  );
};
