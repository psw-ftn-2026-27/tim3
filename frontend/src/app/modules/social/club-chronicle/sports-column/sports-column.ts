import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ChronicleEntryDto } from '../../api/social-api-types';
import { PlacementMedal } from '../placement-medal/placement-medal';

// The Sports column of the club news: the competitions of the month with their medals and places.
@Component({
  imports: [PlacementMedal, RouterLink],
  selector: 'app-sports-column',
  styleUrl: './sports-column.scss',
  templateUrl: './sports-column.html',
})
export class SportsColumn {
  readonly entries = input.required<ChronicleEntryDto[]>();

  // "Dec 8"
  protected date(outingDate: string): string {
    return new Date(outingDate).toLocaleDateString('en-US', {
      day: 'numeric',
      month: 'short',
      timeZone: 'UTC',
    });
  }
}
