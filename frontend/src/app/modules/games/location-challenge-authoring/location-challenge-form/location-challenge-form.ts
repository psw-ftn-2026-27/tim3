import { Component, computed, effect, input, output, signal } from '@angular/core';
import { FormField, form, max, min, required } from '@angular/forms/signals';
import { ImagePicker } from '../../../../shared/images/image-picker/image-picker';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { focusElement } from '../../../../shared/util/focus-element';
import { CreateHiddenPointDto, UpdateLocationChallengeDto } from '../../api/games-api-types';

export interface LocationChallengeFormValue {
  name: string;
  experienceGained: number;
  startLocation: MapLocation | null;
  hiddenPoints: CreateHiddenPointDto[];
}

@Component({
  imports: [FormField, ImagePicker, LocationMap],
  selector: 'app-location-challenge-form',
  styleUrl: './location-challenge-form.scss',
  templateUrl: './location-challenge-form.html',
})
export class LocationChallengeForm {
  readonly initial = input<LocationChallengeFormValue | null>(null);
  // False for a challenge in a competition: only the placement there brings XP.
  readonly awardsExperience = input(true);
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  // The page uploads the photo of the open point and passes its address back here.
  readonly photoAddress = input<string | null>(null);
  readonly photoPending = input(false);
  readonly photoError = input<string | null>(null);

  readonly save = output<UpdateLocationChallengeDto>();
  readonly photoSend = output<File>();
  // Raised once the uploaded photo belongs to an added point, or another one is chosen, so the
  // page forgets its address.
  readonly photoUsed = output<void>();

  protected readonly form = form(signal({ name: '', experienceGained: 1 }), (path) => {
    required(path.name, { message: 'Name is required.' });
    required(path.experienceGained, { message: 'XP is required.' });
    min(path.experienceGained, () => (this.awardsExperience() ? 1 : 0), {
      message: 'XP must be at least 1.',
    });
    max(path.experienceGained, 7000, { message: 'XP must be at most 7000.' });
  });

  protected readonly startLocation = signal<MapLocation | null>(null);
  protected readonly hiddenPoints = signal<CreateHiddenPointDto[]>([]);

  // What the map shows: pin 1 is the start location, the pins after it are the hidden points, and
  // while a point is being added its pin is the last one.
  protected readonly mapLocations = signal<MapLocation[]>([]);

  // The index of the open hidden point, one past the last while adding; null while none is open.
  protected readonly openPoint = signal<number | null>(null);
  protected readonly addingPoint = computed(() => this.openPoint() === this.hiddenPoints().length);
  private readonly openPin = signal<MapLocation | null>(null);
  // The photo the open point already had; a newly chosen photo replaces it.
  private readonly existingPhoto = signal<string | null>(null);
  protected readonly selectedPhoto = signal<File | null>(null);
  protected readonly photo = computed(
    () => this.photoAddress() ?? (this.selectedPhoto() === null ? this.existingPhoto() : null),
  );

  protected readonly canConfirmPoint = computed(
    () => this.photo() !== null && !this.photoPending(),
  );

  protected readonly canSave = computed(
    () =>
      this.form().valid() &&
      this.startLocation() !== null &&
      this.hiddenPoints().length > 0 &&
      this.openPoint() === null &&
      !this.pending(),
  );

  private prefilled = false;

  constructor() {
    effect(() => {
      // Seed the form once with the values the edit page passes in.
      const initial = this.initial();
      if (initial && !this.prefilled) {
        this.prefilled = true;
        this.form().reset({ name: initial.name, experienceGained: initial.experienceGained });
        this.startLocation.set(initial.startLocation);
        this.hiddenPoints.set(initial.hiddenPoints);
        this.showPointsOnMap();
      }
    });
  }

  // The map reports the same number of pins after a drag, and one more after a click.
  protected changeLocations(locations: MapLocation[]): void {
    const open = this.openPoint();
    if (locations.length === this.mapLocations().length) {
      this.mapLocations.set(locations);
      this.startLocation.set(locations[0]);
      this.hiddenPoints.update((points) =>
        points.map((point, i) =>
          i === open
            ? point
            : {
                ...point,
                latitude: locations[i + 1].latitude,
                longitude: locations[i + 1].longitude,
              },
        ),
      );
      if (open !== null) {
        this.openPin.set(locations[open + 1]);
      }
      return;
    }
    const clicked = locations[locations.length - 1];
    if (this.startLocation() === null) {
      this.startLocation.set(clicked);
      this.mapLocations.set(locations);
    } else if (open === null) {
      this.mapLocations.set(locations);
      this.open(this.hiddenPoints().length, clicked, null);
    } else {
      // A point is open, so the click moves its pin.
      this.openPin.set(clicked);
      this.mapLocations.update((pins) => pins.map((pin, i) => (i === open + 1 ? clicked : pin)));
    }
  }

  // Pin 1 is the start location, which has nothing to open.
  protected pickPin(pinIndex: number): void {
    if (pinIndex > 0) {
      this.openHiddenPoint(pinIndex - 1);
    }
  }

  protected openHiddenPoint(index: number): void {
    // An open point is finished first, so its photo is not lost.
    if (this.openPoint() !== null) {
      focusElement('point-form');
      return;
    }
    const point = this.hiddenPoints()[index];
    this.open(index, { latitude: point.latitude, longitude: point.longitude }, point.photo);
  }

  private open(index: number, pin: MapLocation, photo: string | null): void {
    this.openPoint.set(index);
    this.openPin.set(pin);
    this.existingPhoto.set(photo);
    this.selectedPhoto.set(null);
    this.photoUsed.emit();
    focusElement('point-form');
  }

  // The address of the previous photo is dropped, so the point can only get the photo on the screen.
  protected choosePhoto(file: File | null): void {
    this.selectedPhoto.set(file);
    this.photoUsed.emit();
  }

  protected sendPhoto(): void {
    const file = this.selectedPhoto();
    if (file !== null) {
      this.photoSend.emit(file);
    }
  }

  protected confirmPoint(): void {
    const index = this.openPoint();
    const photo = this.photo();
    const pin = this.openPin();
    if (index === null || photo === null || pin === null) {
      return;
    }
    const points = [...this.hiddenPoints()];
    points[index] = { photo, latitude: pin.latitude, longitude: pin.longitude };
    this.hiddenPoints.set(points);
    this.closePoint();
  }

  protected closePoint(): void {
    this.openPoint.set(null);
    this.selectedPhoto.set(null);
    this.photoUsed.emit();
    this.showPointsOnMap();
  }

  protected removePoint(index: number): void {
    this.hiddenPoints.update((points) => points.filter((_, i) => i !== index));
    this.showPointsOnMap();
  }

  private showPointsOnMap(): void {
    const start = this.startLocation();
    this.mapLocations.set([
      ...(start === null ? [] : [start]),
      ...this.hiddenPoints().map(({ latitude, longitude }) => ({ latitude, longitude })),
    ]);
  }

  protected submitForm(event: Event): void {
    event.preventDefault();
    const start = this.startLocation();
    if (start === null) {
      return;
    }
    this.save.emit({
      name: this.form.name().value(),
      startLatitude: start.latitude,
      startLongitude: start.longitude,
      experienceGained: this.awardsExperience() ? this.form.experienceGained().value() : 0,
      hiddenPoints: this.hiddenPoints(),
    });
  }
}
