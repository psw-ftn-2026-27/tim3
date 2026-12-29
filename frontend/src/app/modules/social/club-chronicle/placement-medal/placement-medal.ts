import { Component, input } from '@angular/core';
import { Placement } from '../../api/social-api-types';

// The medal and the place a club won at a competition.
@Component({
  selector: 'app-placement-medal',
  styleUrl: './placement-medal.scss',
  templateUrl: './placement-medal.html',
})
export class PlacementMedal {
  readonly placement = input.required<Placement | null>();
}
