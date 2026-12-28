import { Component, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { focusElement } from '../../../../shared/util/focus-element';
import { OutingAnnouncementDto } from '../../api/social-api-types';

// The outing column of the club page: the announcement of the scheduled outing, or the way in
// to planning one. The club page loads the announcement and sends the cancellation.
@Component({
  selector: 'app-club-outing',
  imports: [RouterLink],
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

  protected readonly confirmingCancel = signal(false);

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
