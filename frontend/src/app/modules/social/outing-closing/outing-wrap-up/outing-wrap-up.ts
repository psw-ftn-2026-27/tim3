import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { OutingWrapUpDto, RecordAttendanceDto } from '../../api/social-api-types';
import { AttendanceForm } from '../attendance-form/attendance-form';
import { OutingClosing } from '../outing-closing';

// The wrap-up of a past outing for the club's owner and moderators: what the advent calendar
// achieved, and the attendance, which becomes an entry in the club's chronicle.
@Component({
  imports: [AttendanceForm, RouterLink],
  selector: 'app-outing-wrap-up',
  styleUrl: './outing-wrap-up.scss',
  templateUrl: './outing-wrap-up.html',
})
export class OutingWrapUp {
  private readonly outingClosing = inject(OutingClosing);
  private readonly router = inject(Router);

  readonly id = input.required<string>();
  readonly outingId = input.required<string>();

  protected readonly wrapUp = httpResource<OutingWrapUpDto>(
    () => `/api/social/clubs/${this.id()}/outings/${this.outingId()}/wrap-up`,
  );

  protected readonly wrapUpErrorStatus = computed(() => {
    const failure = this.wrapUp.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // A refusal with 400 says why: the outing was cancelled or its departure day has not come yet.
  protected readonly refusal = computed(() =>
    serverMessage(this.wrapUp.error(), 'The wrap-up of this outing is not available.'),
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // 0.4 → "40%"
  protected percent(share: number): number {
    return Math.round(share * 100);
  }

  // "2.5"
  protected oneDecimal(value: number): string {
    return (Math.round(value * 10) / 10).toString();
  }

  // 0 → "Nobody got it wrong.", 1 → "1 wrong try per person", 2.5 → "2.5 wrong tries per person"
  protected wrongTries(perPerson: number): string {
    const rounded = this.oneDecimal(perPerson);
    if (rounded === '0') {
      return 'Nobody got it wrong.';
    }
    return rounded === '1' ? '1 wrong try per person' : `${rounded} wrong tries per person`;
  }

  // "Mon 28 Dec"
  protected day(date: string): string {
    return new Date(date).toLocaleDateString('en-GB', {
      weekday: 'short',
      day: 'numeric',
      month: 'short',
      timeZone: 'UTC',
    });
  }

  // "28 December 2026"
  protected departure(date: string): string {
    return new Date(date).toLocaleDateString('en-GB', {
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    });
  }

  protected async record(dto: RecordAttendanceDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.outingClosing.recordAttendance(this.id(), this.outingId(), dto);
      await this.router.navigate(['/social/clubs', this.id(), 'chronicle']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the attendance.'));
      // Another moderator may have saved it meanwhile; the page then links to the chronicle.
      this.wrapUp.reload();
    } finally {
      this.pending.set(false);
    }
  }
}
