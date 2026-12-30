import { HttpErrorResponse } from '@angular/common/http';
import { BannedProblemDetails } from '../../shared/api/identity';

// The server tells the reason and the end of a ban only to a user who has proved who they are,
// with the right password or a Google account.
export function banMessage(failure: unknown): string | null {
  if (!(failure instanceof HttpErrorResponse) || failure.error?.reason !== 'Banned') {
    return null;
  }
  const ban = failure.error as BannedProblemDetails;
  const end =
    ban.bannedUntil === null
      ? 'permanently'
      : 'until ' +
        new Date(ban.bannedUntil).toLocaleString('en', { dateStyle: 'medium', timeStyle: 'short' });
  return `This account is banned ${end}. Reason: ${ban.banReason}`;
}

// The Google account belongs to an existing account whose address is not confirmed. The server's
// message says what to do, and the page adds a link to the first step, a new password.
export function needsNewPassword(failure: unknown): boolean {
  return failure instanceof HttpErrorResponse && failure.error?.reason === 'EmailNotConfirmed';
}
