import { Component, input } from '@angular/core';
import { GroupSizeDto, TourDifficulty, TransportTimeDto } from '../../api/exploration-api-types';

// The facts of a tour, one per row: difficulty, length, group size and transport times. The page
// of a tour looks the same before and after the purchase, so both pages show them with this.
@Component({
  selector: 'app-tour-facts',
  styleUrl: './tour-facts.scss',
  templateUrl: './tour-facts.html',
})
export class TourFacts {
  readonly difficulty = input.required<TourDifficulty>();
  readonly groupSize = input.required<GroupSizeDto | null>();
  readonly transportTimes = input.required<TransportTimeDto[]>();
  // Null when the server does not send the length to the page.
  readonly lengthText = input<string | null>(null);
}
