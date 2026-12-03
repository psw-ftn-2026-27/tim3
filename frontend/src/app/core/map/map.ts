import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, validate } from '@angular/forms/signals';
import { UserPositionDto } from '../../shared/api/maps';
import {
  LocationMap,
  MapCircle,
  MapLocation,
  RouteKind,
} from '../../shared/map/location-map/location-map';
import { UserPositioning } from './user-positioning';

// A few well-known places in Novi Sad, only to show the component.
const START_LOCATIONS: MapLocation[] = [
  { latitude: 45.2551, longitude: 19.8451 },
  { latitude: 45.2556, longitude: 19.8521 },
  { latitude: 45.2522, longitude: 19.8622 },
  { latitude: 45.2461, longitude: 19.8517 },
];

// Another set of places in Novi Sad, standing in for the result of a new search when picking a pin.
const OTHER_LOCATIONS: MapLocation[] = [
  { latitude: 45.2517, longitude: 19.8618 },
  { latitude: 45.2396, longitude: 19.8227 },
  { latitude: 45.2636, longitude: 19.8314 },
];

@Component({
  imports: [FormField, LocationMap],
  selector: 'app-map',
  styleUrl: './map.scss',
  templateUrl: './map.html',
})
export class MapPage {
  // The page holds the sequence: the map reports a new one, and the page passes it back through locations.
  protected readonly locations = signal<MapLocation[]>(START_LOCATIONS);
  protected readonly maxPins = signal<number | null>(null);

  protected readonly route = signal<RouteKind>('none');
  // null until the map reports the length for the chosen route (for example while it waits for the street route).
  protected readonly routeLength = signal<number | null>(null);

  private readonly userPositioning = inject(UserPositioning);

  // Click mode: exactly one is always on, so picking a circle or a pin is never on together
  // with choosing a sequence.
  protected readonly clickMode = signal<'sequence' | 'position' | 'circle' | 'pin'>('sequence');
  protected readonly settingPosition = computed(() => this.clickMode() === 'position');
  protected readonly pickingCircle = computed(() => this.clickMode() === 'circle');
  protected readonly pickingPin = computed(() => this.clickMode() === 'pin');

  // The page holds the picked index: the map reports an index into locations, and the page
  // finds the location through it. Every change of locations clears the index, just as the map
  // clears the highlighted pin.
  protected readonly pickedIndex = signal<number | null>(null);
  protected readonly picked = computed(() => {
    const index = this.pickedIndex();
    return index === null ? null : { number: index + 1, location: this.locations()[index] };
  });

  // The page holds the circle's centre: the map reports the click, and the page passes it back through circle.
  protected readonly circleCenter = signal<MapLocation | null>(null);
  protected readonly radiusForm = form(
    signal<{ radius: number | null }>({ radius: 500 }),
    (path) => {
      validate(path.radius, ({ value }) => {
        const radius = value();
        return radius !== null && radius > 0
          ? null
          : { kind: 'positive', message: 'The radius must be greater than 0.' };
      });
    },
  );
  // Without a centre, or while the radius is not valid, the page passes no circle to the map.
  protected readonly circle = computed<MapCircle | null>(() => {
    const center = this.circleCenter();
    const radius = this.radiusForm.radius().value();
    if (center === null || radius === null || !this.radiusForm.radius().valid()) {
      return null;
    }
    return { center, radiusInMetres: radius };
  });
  // The user's saved position. While it loads, or when reading it fails, the resource has no
  // value and the map draws no pin.
  protected readonly userPosition = httpResource<UserPositionDto>(
    () => '/api/maps/user-positions/me',
  );
  protected readonly position = computed<MapLocation | null>(() => {
    if (!this.userPosition.hasValue()) {
      return null;
    }
    const position = this.userPosition.value();
    return { latitude: position.latitude, longitude: position.longitude };
  });
  // Only 404 means the user has not set a position yet; 401 or 500 do not.
  protected readonly positionErrorStatus = computed(() => {
    const failure = this.userPosition.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
  protected readonly positionMissing = computed(() => this.positionErrorStatus() === 404);
  protected readonly positionError = signal<string | null>(null);

  protected select(route: RouteKind): void {
    if (route === this.route()) {
      return;
    }
    this.route.set(route);
    this.routeLength.set(null);
  }

  // Changing the limit resets the sequence: four locations, or an empty map for a limit of 1.
  protected selectLimit(maxPins: number | null): void {
    if (maxPins === this.maxPins()) {
      return;
    }
    this.maxPins.set(maxPins);
    // A copy is a new array, so the map clears the highlighted pin even when the same start comes back.
    this.locations.set(maxPins === 1 ? [] : [...START_LOCATIONS]);
    this.routeLength.set(null);
    this.pickedIndex.set(null);
  }

  protected changeLocations(locations: MapLocation[]): void {
    this.locations.set(locations);
    this.routeLength.set(null);
    this.pickedIndex.set(null);
  }

  // Stands in for a new search: the page passes a new array (a copy, even when the same set is
  // chosen again), and changeLocations also clears the picked index.
  protected showOtherLocations(): void {
    this.changeLocations([...OTHER_LOCATIONS]);
  }

  // The pin moves only after the server saves the position and the page reads it again; until
  // then the pin stays where it was.
  protected async setPosition(position: MapLocation): Promise<void> {
    this.positionError.set(null);
    try {
      await this.userPositioning.setPosition(position);
      this.userPosition.reload();
    } catch {
      this.positionError.set('The position was not saved.');
    }
  }
}
