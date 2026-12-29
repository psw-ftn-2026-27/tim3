import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChronicleEntryDto } from '../../api/social-api-types';
import { AdventMark } from '../advent-mark/advent-mark';
import { PlacementMedal } from '../placement-medal/placement-medal';

// A short story of the club news: the whole block is a link to the story. A story without photos
// shows only its text, without an empty frame.
@Component({
  imports: [AdventMark, PlacementMedal, RouterLink],
  selector: 'app-story-teaser',
  styleUrl: './story-teaser.scss',
  templateUrl: './story-teaser.html',
})
export class StoryTeaser {
  readonly entry = input.required<ChronicleEntryDto>();
  // Wide puts the photo on the left and the text on the right, for a story that has a row to itself.
  readonly wide = input(false);
  // A card of its own, where the story does not stand inside the newspaper's card.
  readonly card = input(false);

  // "Dec 8, 2026"
  protected date(outingDate: string): string {
    return new Date(outingDate).toLocaleDateString('en-US', {
      day: 'numeric',
      month: 'short',
      year: 'numeric',
      timeZone: 'UTC',
    });
  }
}
