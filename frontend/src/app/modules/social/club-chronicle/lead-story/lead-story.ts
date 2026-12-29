import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChronicleEntryDto } from '../../api/social-api-types';
import { AdventMark } from '../advent-mark/advent-mark';
import { PlacementMedal } from '../placement-medal/placement-medal';

// The lead story of a month: the newest outing, or the newest competition when the month has no outing.
@Component({
  imports: [AdventMark, PlacementMedal, RouterLink],
  selector: 'app-lead-story',
  styleUrl: './lead-story.scss',
  templateUrl: './lead-story.html',
})
export class LeadStory {
  readonly entry = input.required<ChronicleEntryDto>();

  // "Saturday, December 8, 2026"
  protected readonly date = computed(() =>
    new Date(this.entry().outingDate).toLocaleDateString('en-US', {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    }),
  );

  // A short text in two columns would leave a narrow column with empty space beside it.
  protected readonly twoColumns = computed(() => this.entry().description.length > 400);

  protected readonly people = computed(() => {
    const count = this.entry().participants.length;
    return count === 1 ? '1 person' : `${count} people`;
  });
}
