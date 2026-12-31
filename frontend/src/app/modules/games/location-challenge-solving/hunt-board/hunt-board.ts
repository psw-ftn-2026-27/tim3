import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  LocationMap,
  MapCircle,
  MapLocation,
} from '../../../../shared/map/location-map/location-map';
import { LocationChallengeHuntDto } from '../../api/games-api-types';

// The search for the hidden points: the map with the circle, the check and the photos. Shown on the
// location challenge page and in a race, where a challenge brings no XP of its own.
@Component({
  imports: [LocationMap, RouterLink],
  selector: 'app-hunt-board',
  styleUrl: './hunt-board.scss',
  templateUrl: './hunt-board.html',
})
export class HuntBoard {
  readonly hunt = input.required<LocationChallengeHuntDto>();
  readonly position = input.required<MapLocation | null>();
  readonly positionMissing = input.required<boolean>();
  readonly positionError = input.required<string | null>();
  readonly pending = input.required<boolean>();
  readonly error = input.required<string | null>();
  readonly success = input.required<string | null>();
  readonly inRace = input(false);

  readonly positionSet = output<MapLocation>();
  readonly check = output<void>();

  // Only discovered points come with a location, so only they are pins on the map.
  protected readonly discoveredLocations = computed<MapLocation[]>(() => {
    const locations: MapLocation[] = [];
    for (const point of this.hunt().hiddenPoints) {
      if (point.latitude !== null && point.longitude !== null) {
        locations.push({ latitude: point.latitude, longitude: point.longitude });
      }
    }
    return locations;
  });

  protected readonly circle = computed<MapCircle | null>(() => {
    const searchCircle = this.hunt().searchCircle;
    if (searchCircle === null) {
      return null;
    }
    return {
      center: { latitude: searchCircle.centerLatitude, longitude: searchCircle.centerLongitude },
      radiusInMetres: searchCircle.radius,
    };
  });
}
