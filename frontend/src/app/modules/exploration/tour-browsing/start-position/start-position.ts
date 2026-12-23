import { Component, input, output } from '@angular/core';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';

// A tour cannot start before the explorer has a position, so the page shows this map in place:
// a click sets the position, and the button starts the tour.
@Component({
  imports: [LocationMap],
  selector: 'app-start-position',
  styleUrl: './start-position.scss',
  templateUrl: './start-position.html',
})
export class StartPosition {
  // null until the explorer sets a position.
  readonly position = input.required<MapLocation | null>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);

  readonly positionSet = output<MapLocation>();
  readonly start = output();
}
