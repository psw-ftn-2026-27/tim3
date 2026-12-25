import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormField, form, min, minLength, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Analytics } from '../../../../shared/analytics/analytics';
import { ImagePicker } from '../../../../shared/images/image-picker/image-picker';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  KeyPointInputDto,
  TourDifficulty,
  TourDto,
  TourKeyPointsDto,
  TransportTimeDto,
} from '../../api/exploration-api-types';
import { ChecklistItem, TourChecklist } from '../tour-checklist/tour-checklist';
import { TourAuthoring } from '../tour-authoring';

const MIN_DESCRIPTION_LENGTH = 100;
const MIN_KEY_POINTS = 2;
const MAX_EC_AMOUNT = 2_147_483_647;

// The whole tour on one page: a new one (/create) or a saved draft (/mine/:id/edit).
// The server takes it in parts, so saving sends one request after another. The page remembers
// what was saved, and the next save continues from there instead of making a second tour.
@Component({
  imports: [FormField, ImagePicker, LocationMap, RouterLink, TourChecklist],
  selector: 'app-create-tour',
  styleUrl: './create-tour.scss',
  templateUrl: './create-tour.html',
  host: { '(window:beforeunload)': 'warnBeforeUnload($event)' },
})
export class CreateTour {
  private readonly tourAuthoring = inject(TourAuthoring);
  private readonly imageUploading = inject(ImageUploading);
  private readonly router = inject(Router);
  private readonly analytics = inject(Analytics);

  // Only a saved draft has an id in the address.
  readonly id = input<string>();

  protected readonly myTours = httpResource<TourDto[]>(() =>
    this.id() === undefined ? undefined : '/api/exploration/tours/mine',
  );
  protected readonly savedKeyPoints = httpResource<TourKeyPointsDto>(() =>
    this.id() === undefined ? undefined : `/api/exploration/tours/${this.id()}/key-points`,
  );

  protected readonly loadErrorStatus = computed(() => {
    const failure = this.myTours.error() ?? this.savedKeyPoints.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
  protected readonly loadFailed = computed(
    () =>
      this.myTours.error() !== undefined ||
      this.savedKeyPoints.error() !== undefined ||
      (this.myTours.hasValue() && !this.myTours.value().some((tour) => tour.id === this.id())),
  );

  // The tour as the server has it; null until the first save. The server cannot change its
  // name, description, difficulty, tags and group size, so the page then only shows them.
  protected readonly savedTour = signal<TourDto | null>(null);
  protected readonly savedTimes = signal<TransportTimeDto[]>([]);

  protected readonly ready = computed(() => this.id() === undefined || this.savedTour() !== null);

  protected readonly form = form(
    signal({
      name: '',
      description: '',
      difficulty: 'Easy' as TourDifficulty,
      tags: '',
      groupSizeFrom: null as number | null,
      groupSizeTo: null as number | null,
    }),
    (path) => {
      required(path.name, { message: 'Name is required.' });
      required(path.description, { message: 'Description is required.' });
      minLength(path.description, MIN_DESCRIPTION_LENGTH, {
        message: `Write at least ${MIN_DESCRIPTION_LENGTH} characters.`,
      });
      validate(path.tags, ({ value }) =>
        toTags(value()).length > 0 ? null : { kind: 'tags', message: 'Add at least one tag.' },
      );
      required(path.groupSizeFrom, { message: 'From is required.' });
      min(path.groupSizeFrom, 1, { message: 'From must be at least 1.' });
      validate(path.groupSizeFrom, ({ value }) => wholeNumber(value(), 'From'));
      required(path.groupSizeTo, { message: 'To is required.' });
      validate(path.groupSizeTo, ({ value }) => wholeNumber(value(), 'To'));
      validate(path.groupSizeTo, ({ value, valueOf }) => {
        const from = valueOf(path.groupSizeFrom);
        const to = value();
        return from === null || to === null || to >= from
          ? null
          : { kind: 'range', message: 'To must be greater than or equal to From.' };
      });
    },
  );

  protected readonly descriptionLength = computed(() => this.form.description().value().length);

  // Minutes for each transport; an empty field means the tour is not meant for it.
  protected readonly timesForm = form(
    signal({
      Walking: null as number | null,
      Bicycle: null as number | null,
      Car: null as number | null,
    }),
    (path) => {
      for (const minutes of [path.Walking, path.Bicycle, path.Car]) {
        min(minutes, 1, { message: 'Enter at least 1 minute.' });
        validate(minutes, ({ value }) => wholeNumber(value(), 'Minutes'));
      }
    },
  );

  protected readonly transports = [
    { mode: 'Walking' as const, label: 'Walking' },
    { mode: 'Bicycle' as const, label: 'Bicycle' },
    { mode: 'Car' as const, label: 'Car' },
  ];

  protected readonly priceForm = form(
    signal({ price: '' as '' | 'Free' | 'Paid', amount: null as number | null }),
    (path) => {
      required(path.price, { message: 'Choose Free or Paid.' });
      validate(path.amount, ({ value, valueOf }) => {
        const amount = value();
        if (valueOf(path.price) !== 'Paid') {
          return null;
        }
        return amount !== null && Number.isInteger(amount) && amount >= 1 && amount <= MAX_EC_AMOUNT
          ? null
          : { kind: 'amount', message: 'Enter a whole amount of at least 1 EC.' };
      });
    },
  );

  protected readonly keyPoints = signal<KeyPointInputDto[]>([]);
  private readonly keyPointsChanged = signal(false);

  // What the map shows: the key points and, while the form is open, the point being placed.
  protected readonly mapLocations = signal<MapLocation[]>([]);
  // The length the map reports for the pins it shows; null until it arrives.
  protected readonly routeLength = signal<number | null>(null);
  protected readonly straightLine = signal(false);

  protected readonly pointForm = form(signal(EMPTY_POINT), (path) => {
    required(path.name, { message: 'Name is required.' });
    required(path.description, { message: 'Description is required.' });
    required(path.imageAddress, { message: 'Image is required.' });
  });
  // The number of the open key point, one past the last while adding; null while closed.
  protected readonly openPoint = signal<number | null>(null);
  protected readonly addingPoint = computed(() => this.openPoint() === this.keyPoints().length);

  protected readonly selectedImage = signal<File | null>(null);
  protected readonly uploading = signal(false);
  protected readonly imageError = signal<string | null>(null);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);
  // After a try to save or publish, every field shows what is missing.
  protected readonly showErrors = signal(false);
  protected readonly showPointErrors = signal(false);

  private readonly hasTransportTime = computed(
    () =>
      this.savedTimes().length > 0 ||
      (this.timesForm().valid() &&
        this.transports.some(({ mode }) => this.timesForm[mode]().value() !== null)),
  );

  protected readonly checklist = computed<ChecklistItem[]>(() => {
    const saved = this.savedTour() !== null;
    const points = Math.min(this.keyPoints().length, MIN_KEY_POINTS);
    const length = Math.min(this.descriptionLength(), MIN_DESCRIPTION_LENGTH);
    return [
      { label: 'Name', done: saved || this.form.name().valid(), target: 'name' },
      {
        label: `Description ${length}/${MIN_DESCRIPTION_LENGTH}`,
        done: length >= MIN_DESCRIPTION_LENGTH && (saved || this.form.description().valid()),
        target: 'description',
      },
      { label: 'Tags', done: saved || this.form.tags().valid(), target: 'tags' },
      {
        label: 'Group size',
        done: saved || (this.form.groupSizeFrom().valid() && this.form.groupSizeTo().valid()),
        target: 'group-size-from',
      },
      {
        label: 'Key points ' + `${points}/${MIN_KEY_POINTS}`,
        done: points >= MIN_KEY_POINTS && this.openPoint() === null,
        target: this.openPoint() === null ? 'key-points-title' : 'point-name',
      },
      { label: 'Transport time', done: this.hasTransportTime(), target: 'minutes-Walking' },
      { label: 'Price', done: this.priceForm().valid(), target: 'price-free' },
    ];
  });

  private prefilled = false;

  constructor() {
    // Seeds the page once the saved draft arrives from the server.
    effect(() => {
      if (this.prefilled || !this.myTours.hasValue() || !this.savedKeyPoints.hasValue()) {
        return;
      }
      const tour = this.myTours.value().find((mine) => mine.id === this.id());
      if (tour === undefined) {
        return;
      }
      this.prefilled = true;
      this.form.description().value.set(tour.description);
      this.savedTimes.set(tour.transportTimes);
      this.keyPoints.set(
        this.savedKeyPoints.value().keyPoints.map((point) => ({
          name: point.name,
          description: point.description,
          imageAddress: point.imageAddress,
          location: point.location,
          secret: point.secret,
          visibleWithoutPurchase: point.visibleWithoutPurchase,
        })),
      );
      this.showKeyPointsOnMap();
      this.savedTour.set(tour);
    });
  }

  // What would be lost by leaving. The price is left out, because a draft never keeps it.
  private hasUnsavedChanges(): boolean {
    return (
      (this.savedTour() === null && this.form().dirty()) ||
      this.timesForm().dirty() ||
      this.keyPointsChanged() ||
      this.openPoint() !== null
    );
  }

  private answerLeaving: ((leave: boolean) => void) | null = null;

  // The route asks before the user goes to another page (exploration.routes.ts). With unsaved
  // changes the question opens, and the router waits for the answer.
  canLeave(): boolean | Promise<boolean> {
    if (!this.hasUnsavedChanges()) {
      return true;
    }
    this.leaveDialog().showModal();
    return new Promise((resolve) => (this.answerLeaving = resolve));
  }

  protected answerLeave(leave: boolean): void {
    this.leaveDialog().close();
    this.answerLeaving?.(leave);
    this.answerLeaving = null;
  }

  // Closing the tab or refreshing the page is asked about by the browser itself.
  protected warnBeforeUnload(event: Event): void {
    if (this.hasUnsavedChanges()) {
      event.preventDefault();
    }
  }

  private leaveDialog(): HTMLDialogElement {
    return document.getElementById('leave-dialog') as HTMLDialogElement;
  }

  protected goTo(item: ChecklistItem): void {
    focusElement(
      this.savedTour() !== null && item.target === 'description' ? 'saved-tour' : item.target,
    );
  }

  protected savedMinutes(mode: string): number | null {
    return this.savedTimes().find((time) => time.transport === mode)?.minutes ?? null;
  }

  // The map reports the whole sequence: one more location is a click on the empty map, the
  // same number is a dragged pin.
  protected changeLocations(locations: MapLocation[]): void {
    const open = this.openPoint();
    if (locations.length === this.mapLocations().length) {
      this.setMapLocations(locations);
      if (open !== null) {
        this.pointForm.location().value.set(locations[open]);
      }
      this.changeKeyPoints(
        this.keyPoints().map((point, i) =>
          i === open ? point : { ...point, location: locations[i] },
        ),
      );
      return;
    }
    const clicked = locations[locations.length - 1];
    if (open === null) {
      this.setMapLocations(locations);
      this.openForm(this.keyPoints().length, { ...EMPTY_POINT, location: clicked });
    } else {
      // The form is open, so the click moves its pin.
      this.pointForm.location().value.set(clicked);
      this.setMapLocations(
        this.mapLocations().map((location, i) => (i === open ? clicked : location)),
      );
    }
  }

  protected openKeyPoint(index: number): void {
    if (this.openPoint() !== null) {
      // The open form is finished first, so nothing typed in it is lost.
      focusElement('point-name');
      return;
    }
    const point = this.keyPoints()[index];
    this.openForm(index, {
      name: point.name,
      description: point.description,
      secret: point.secret ?? '',
      visibleWithoutPurchase: point.visibleWithoutPurchase,
      imageAddress: point.imageAddress,
      location: point.location,
    });
  }

  protected confirmPoint(event: Event): void {
    event.preventDefault();
    const index = this.openPoint();
    if (index === null || this.uploading()) {
      return;
    }
    if (!this.pointForm().valid()) {
      this.showPointErrors.set(true);
      focusElement(
        !this.pointForm.name().valid()
          ? 'point-name'
          : !this.pointForm.description().valid()
            ? 'point-description'
            : 'point-image',
      );
      return;
    }
    const secret = this.pointForm.secret().value();
    const point: KeyPointInputDto = {
      name: this.pointForm.name().value(),
      description: this.pointForm.description().value(),
      imageAddress: this.pointForm.imageAddress().value(),
      location: this.pointForm.location().value(),
      secret: secret === '' ? null : secret,
      visibleWithoutPurchase: this.pointForm.visibleWithoutPurchase().value(),
    };
    const points = [...this.keyPoints()];
    points[index] = point;
    this.changeKeyPoints(points);
    this.openPoint.set(null);
    focusElement('key-points-title');
  }

  protected cancelPoint(): void {
    this.openPoint.set(null);
    this.showKeyPointsOnMap();
    focusElement('key-points-title');
  }

  protected removePoint(index: number): void {
    this.changeKeyPoints(this.keyPoints().filter((_, i) => i !== index));
    this.openPoint.set(null);
    this.showKeyPointsOnMap();
    focusElement('key-points-title');
  }

  // Swaps the key point with its neighbour above (-1) or below (+1).
  protected movePoint(index: number, step: -1 | 1): void {
    const points = [...this.keyPoints()];
    [points[index], points[index + step]] = [points[index + step], points[index]];
    this.changeKeyPoints(points);
    this.showKeyPointsOnMap();
  }

  protected selectImage(file: File | null): void {
    this.imageError.set(null);
    this.selectedImage.set(file);
  }

  // A failed upload leaves the key point's existing image in place.
  protected async sendImage(): Promise<void> {
    const file = this.selectedImage();
    if (file === null) {
      return;
    }
    this.uploading.set(true);
    try {
      const saved = await this.imageUploading.upload(file);
      this.pointForm.imageAddress().value.set(saved.address);
    } catch (failure) {
      this.imageError.set(serverMessage(failure, 'Could not upload the image.'));
    } finally {
      this.selectedImage.set(null);
      this.uploading.set(false);
    }
  }

  protected async saveDraft(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.canSave()) {
      return;
    }
    this.start();
    try {
      await this.save();
      this.success.set('Draft saved. You can finish it later from My tours.');
    } catch (failure) {
      this.showFailure(failure, 'Could not save the draft.');
    } finally {
      this.pending.set(false);
    }
  }

  protected async publish(): Promise<void> {
    const missing = this.checklist().find((item) => !item.done);
    if (missing !== undefined) {
      this.showErrors.set(true);
      this.goTo(missing);
      return;
    }
    if (!this.canSave()) {
      return;
    }
    this.start();
    try {
      const tour = await this.save();
      const isFree = this.priceForm.price().value() === 'Free';
      await this.tourAuthoring.publish(tour.id, {
        isFree,
        amount: isFree ? null : this.priceForm.amount().value(),
      });
      this.analytics.record('tour_published', { tour_id: tour.id, publication: 'first' });
      await this.router.navigate(['/exploration/tours', tour.id], {
        queryParams: { from: 'mine' },
      });
    } catch (failure) {
      this.showFailure(failure, 'Could not publish the tour.');
    } finally {
      this.pending.set(false);
    }
  }

  // A draft needs valid basics and no half-finished part; the rest may wait.
  private canSave(): boolean {
    if (this.pending()) {
      return false;
    }
    const invalid = this.checklist()
      .slice(0, 4)
      .find((item) => !item.done && this.savedTour() === null);
    if (invalid !== undefined) {
      this.showErrors.set(true);
      this.goTo(invalid);
      return false;
    }
    if (this.openPoint() !== null) {
      this.showPointErrors.set(true);
      this.error.set('Finish or cancel the open key point first.');
      focusElement('point-name');
      return false;
    }
    if (!this.timesForm().valid()) {
      this.showErrors.set(true);
      focusElement('minutes-Walking');
      return false;
    }
    if (this.keyPointsChanged() && this.routeLength() === null) {
      this.error.set('The route is still being measured. Try again in a moment.');
      return false;
    }
    return true;
  }

  // Sends what the server does not have yet, in the order it needs.
  private async save(): Promise<TourDto> {
    let tour = this.savedTour();
    if (tour === null) {
      tour = await this.tourAuthoring.create({
        name: this.form.name().value(),
        description: this.form.description().value(),
        difficulty: this.form.difficulty().value(),
        tags: toTags(this.form.tags().value()),
        recommendedGroupSize: {
          from: this.form.groupSizeFrom().value() ?? 1,
          to: this.form.groupSizeTo().value() ?? 1,
        },
      });
      this.savedTour.set(tour);
      this.form().reset();
    }
    for (const { mode } of this.transports) {
      const minutes = this.timesForm[mode]().value();
      if (minutes !== null && this.savedMinutes(mode) === null) {
        const time: TransportTimeDto = { transport: mode, minutes };
        await this.tourAuthoring.addTransportTime(tour.id, time);
        this.savedTimes.update((times) => [...times, time]);
      }
    }
    this.timesForm().reset();
    if (this.keyPointsChanged()) {
      await this.tourAuthoring.defineKeyPoints(tour.id, {
        keyPoints: this.keyPoints(),
        length: { kilometres: this.routeLength() ?? 0, isStraightLine: this.straightLine() },
      });
      this.keyPointsChanged.set(false);
    }
    return tour;
  }

  private start(): void {
    this.pending.set(true);
    this.error.set(null);
    this.success.set(null);
  }

  private showFailure(failure: unknown, fallback: string): void {
    const message = serverMessage(failure, fallback);
    this.error.set(
      this.savedTour() === null
        ? message
        : `${message} What was saved so far is kept as a draft, so you can try again.`,
    );
  }

  private openForm(index: number, point: typeof EMPTY_POINT): void {
    this.selectedImage.set(null);
    this.imageError.set(null);
    this.showPointErrors.set(false);
    this.error.set(null);
    this.pointForm().reset(point);
    this.openPoint.set(index);
    focusElement('point-name');
  }

  private changeKeyPoints(points: KeyPointInputDto[]): void {
    this.keyPoints.set(points);
    this.keyPointsChanged.set(true);
    this.success.set(null);
  }

  private showKeyPointsOnMap(): void {
    this.setMapLocations(
      this.keyPoints().flatMap((point) => (point.location === null ? [] : [point.location])),
    );
  }

  // Other pins mean another route, so the old length no longer applies.
  private setMapLocations(locations: MapLocation[]): void {
    this.mapLocations.set(locations);
    this.routeLength.set(null);
    this.straightLine.set(false);
  }
}

// A new key point is not visible without purchase until the author marks it.
const EMPTY_POINT = {
  name: '',
  description: '',
  secret: '',
  visibleWithoutPurchase: false,
  imageAddress: '',
  location: null as MapLocation | null,
};

function toTags(text: string): string[] {
  return text
    .split(',')
    .map((tag) => tag.trim())
    .filter((tag) => tag !== '');
}

function wholeNumber(value: number | null, name: string): { kind: string; message: string } | null {
  return value === null || Number.isInteger(value)
    ? null
    : { kind: 'integer', message: `${name} must be a whole number.` };
}
