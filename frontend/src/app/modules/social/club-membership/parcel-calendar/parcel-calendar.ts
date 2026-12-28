import { Component, input, output } from '@angular/core';
import { CalendarParcelDto, OutingCalendarDto } from '../../api/social-api-types';

const DAY_IN_MS = 24 * 60 * 60 * 1000;

// The gifts of the advent calendar card (ClubOuting): one wrapped gift for each day until the
// departure. The puzzle of the opened one stands under them (ParcelPuzzle). The club page loads
// the calendar and sends the commands.
@Component({
  selector: 'app-parcel-calendar',
  templateUrl: './parcel-calendar.html',
  styleUrl: './parcel-calendar.scss',
})
export class ParcelCalendar {
  readonly calendar = input<OutingCalendarDto | null>(null);
  readonly loading = input(false);
  readonly failed = input(false);
  // Today in Serbia, "2026-12-28", to say in how many days a locked gift opens.
  readonly today = input.required<string>();
  // The day whose puzzle is shown under the gifts, "2026-12-28".
  readonly openDay = input<string | null>(null);
  readonly pending = input(false);
  readonly openError = input<string | null>(null);
  readonly openParcel = output<string>();
  readonly retry = output<void>();

  // The server decides who may open a parcel; a locked one cannot be opened by anybody.
  protected canOpen(parcel: CalendarParcelDto): boolean {
    return (this.calendar()?.canSolve ?? false) && parcel.state !== 'Locked';
  }

  // Yesterday's parcels are untied, and so is today's once it was opened.
  protected isTied(parcel: CalendarParcelDto): boolean {
    return parcel.state === 'Locked' || (parcel.state === 'Today' && !parcel.isOpened);
  }

  // The line under the date: "Open me", "Tomorrow", "In 2 days"; a solved gift has its checkmark.
  protected caption(parcel: CalendarParcelDto): string | null {
    if (parcel.isSolved) {
      return null;
    }
    if (parcel.state === 'Locked') {
      return this.opensIn(parcel.day);
    }
    if (parcel.state === 'Today') {
      return this.calendar()?.canSolve && !parcel.isOpened ? 'Open me' : 'Today';
    }
    return this.calendar()?.canSolve ? 'Not solved' : null;
  }

  // "Mon 28 Dec, today's gift, solved" or "Wed 30 Dec, locked, in 2 days"
  protected parcelLabel(parcel: CalendarParcelDto): string {
    const parts = [this.dayLabel(parcel.day)];
    if (parcel.state === 'Today') {
      parts.push("today's gift");
    }
    if (parcel.state === 'Locked') {
      parts.push('locked', this.opensIn(parcel.day).toLowerCase());
    }
    if (parcel.isSolved) {
      parts.push('solved');
    }
    return parts.join(', ');
  }

  // "Mon"
  protected weekday(day: string): string {
    return new Date(day).toLocaleDateString('en-GB', { weekday: 'short', timeZone: 'UTC' });
  }

  // "28"
  protected dayOfMonth(day: string): string {
    return new Date(day).toLocaleDateString('en-GB', { day: 'numeric', timeZone: 'UTC' });
  }

  // "Tomorrow" or "In 2 days"; both dates are midnight UTC, so the difference is whole days.
  private opensIn(day: string): string {
    const days = Math.round((Date.parse(day) - Date.parse(this.today())) / DAY_IN_MS);
    return days <= 1 ? 'Tomorrow' : `In ${days} days`;
  }

  // "Mon 28 Dec"
  private dayLabel(day: string): string {
    return new Date(day).toLocaleDateString('en-GB', {
      weekday: 'short',
      day: 'numeric',
      month: 'short',
      timeZone: 'UTC',
    });
  }
}
