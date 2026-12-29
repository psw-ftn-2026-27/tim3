import { Component, computed, input, output, signal } from '@angular/core';
import { FieldTree } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { focusElement } from '../../../../shared/util/focus-element';
import { OutingAnnouncementDto, OutingCalendarDto } from '../../api/social-api-types';
import { ParcelCalendar } from '../parcel-calendar/parcel-calendar';
import { ParcelPuzzle } from '../parcel-puzzle/parcel-puzzle';

const DAY_IN_MS = 24 * 60 * 60 * 1000;

// The advent calendar card of the club page: the scheduled outing with a countdown, its gifts
// (ParcelCalendar) and the puzzle of the opened one (ParcelPuzzle) in the middle, its details at
// the bottom, and on the departure day the destination and, for the organizers, the way in to its
// wrap-up. Without an outing the organizers see the way in to planning one. The club page loads
// the announcement and the calendar, owns the answer form and sends the commands; this card only
// passes the inputs and outputs of the gifts on.
@Component({
  selector: 'app-club-outing',
  imports: [ParcelCalendar, ParcelPuzzle, RouterLink],
  templateUrl: './club-outing.html',
  styleUrl: './club-outing.scss',
})
export class ClubOuting {
  readonly clubId = input.required<string>();
  readonly announcement = input<OutingAnnouncementDto | null>(null);
  readonly canPlan = input(false);
  readonly loading = input(false);
  readonly failed = input(false);
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  readonly cancelOuting = output<string>();
  readonly retry = output<void>();

  // The gifts and the puzzle, passed on to ParcelCalendar and ParcelPuzzle.
  readonly calendar = input<OutingCalendarDto | null>(null);
  readonly calendarLoading = input(false);
  readonly calendarFailed = input(false);
  readonly openDay = input<string | null>(null);
  readonly answer = input.required<FieldTree<string>>();
  readonly answerCorrect = input<boolean | null>(null);
  readonly openError = input<string | null>(null);
  readonly answerError = input<string | null>(null);
  readonly openParcel = output<string>();
  readonly submitAnswer = output<Event>();
  readonly retryCalendar = output<void>();

  protected readonly confirmingCancel = signal(false);

  // Today in Serbia, "2026-12-28", because the server counts the days by Serbian time.
  protected readonly today = new Intl.DateTimeFormat('en-CA', {
    timeZone: 'Europe/Belgrade',
  }).format(new Date());

  // The gift whose puzzle is shown under the gifts.
  protected readonly openedParcel = computed(
    () => this.calendar()?.parcels.find((parcel) => parcel.day === this.openDay()) ?? null,
  );

  // The server sends the destination only from the departure day on.
  protected readonly destination = computed(() => this.calendar()?.destination ?? null);

  // "3 days to go", "1 day to go"; nothing on the departure day.
  protected readonly countdown = computed(() => {
    const announcement = this.announcement();
    if (announcement === null || this.destination() !== null) {
      return null;
    }
    const days = Math.round(
      (Date.parse(announcement.departureDate) - Date.parse(this.today)) / DAY_IN_MS,
    );
    if (days < 1) {
      return null;
    }
    return days === 1 ? '1 day to go' : `${days} days to go`;
  });

  protected askToCancel(): void {
    this.confirmingCancel.set(true);
    focusElement('cancel-outing');
  }

  protected confirmCancel(outingId: string): void {
    this.confirmingCancel.set(false);
    this.cancelOuting.emit(outingId);
  }

  // "Mon 28 Dec"
  protected departure(departureDate: string): string {
    return new Date(departureDate).toLocaleDateString('en-GB', {
      weekday: 'short',
      day: 'numeric',
      month: 'short',
      timeZone: 'UTC',
    });
  }

  // "09:30"
  protected gathering(gatheringTime: string): string {
    return gatheringTime.slice(0, 5);
  }
}
