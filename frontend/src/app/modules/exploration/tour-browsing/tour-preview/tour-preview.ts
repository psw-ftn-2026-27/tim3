import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { Analytics } from '../../../../shared/analytics/analytics';
import { UserPositionDto } from '../../../../shared/api/maps';
import { PageResult } from '../../../../shared/api/page-result';
import { AddToCart } from '../../../../shared/cart/add-to-cart/add-to-cart';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ActiveTourDto,
  AssessmentResultDto,
  TourDto,
  TourPreviewDto,
  TourReviewsDto,
  VisitSlotInputDto,
} from '../../api/exploration-api-types';
import { SlotAssessment } from '../slot-assessment/slot-assessment';
import { StartPosition } from '../start-position/start-position';
import { TourBrowsing } from '../tour-browsing';
import { TourFacts } from '../tour-facts/tour-facts';
import { TourReviews } from '../tour-reviews/tour-reviews';

@Component({
  imports: [
    AddToCart,
    LocationMap,
    RouterLink,
    SlotAssessment,
    StartPosition,
    TourFacts,
    TourReviews,
  ],
  selector: 'app-tour-preview',
  styleUrl: './tour-preview.scss',
  templateUrl: './tour-preview.html',
})
export class TourPreview {
  private readonly auth = inject(Auth);
  private readonly tourBrowsing = inject(TourBrowsing);
  private readonly router = inject(Router);
  private readonly analytics = inject(Analytics);
  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  readonly id = input.required<string>();
  // The page the user came from, from the address (?from=mine).
  readonly from = input<string>();

  protected readonly tour = httpResource<TourPreviewDto>(
    () => `/api/exploration/tours/${this.id()}`,
  );

  // A failure here shows only inside the Reviews card; the rest of the page still works.
  protected readonly reviews = httpResource<TourReviewsDto>(
    () => `/api/exploration/tours/${this.id()}/reviews`,
  );

  // The chosen visit; null until the day, the departure and the transport mode are all chosen, so
  // the forecast is not asked for before that. A failure shows only inside this section.
  protected readonly slot = signal<VisitSlotInputDto | null>(null);
  protected readonly assessment = httpResource<AssessmentResultDto>(() => {
    const slot = this.slot();
    return slot === null
      ? undefined
      : {
          url: `/api/exploration/tours/${this.id()}/slot-assessment`,
          params: { transport: slot.transport, departure: slot.departure },
        };
  });

  // A bought tour is opened instead of sold again. 100 is the largest page the server returns.
  protected readonly purchased = httpResource<PageResult<TourDto>>(() =>
    this.isExplorer() ? '/api/exploration/tours/purchased?page=1&pageSize=100' : undefined,
  );
  protected readonly isPurchased = computed(
    () =>
      this.purchased.hasValue() &&
      this.purchased.value().items.some((purchased) => purchased.id === this.id()),
  );

  // During a trial or with Epic the tour may already be running; then the page offers to continue it.
  protected readonly activeTour = httpResource<ActiveTourDto>(() =>
    this.tour.hasValue() &&
    (this.tour.value().trial?.state === 'Active' || this.tour.value().opensWithSubscription)
      ? '/api/exploration/tour-executions/active'
      : undefined,
  );
  protected readonly isActiveTour = computed(
    () => this.activeTour.hasValue() && this.activeTour.value().tourId === this.id(),
  );

  protected readonly tourErrorStatus = computed(() => {
    const failure = this.tour.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The server sends only the key points visible without purchase, so every one gets a pin.
  protected readonly locations = computed<MapLocation[]>(() =>
    (this.tour.value()?.keyPoints ?? []).map((point) => point.location),
  );

  // The stored length of the whole tour; 0 means it was never measured. A length measured in a
  // straight line is only approximate.
  protected readonly lengthText = computed(() => {
    const length = this.tour.value()?.length;
    if (length === undefined || length.kilometres === 0) {
      return 'Not measured yet';
    }
    return length.isStraightLine
      ? `about ${length.kilometres.toFixed(1)} km`
      : `${length.kilometres.toFixed(2)} km`;
  });

  // The trial link is shown only to an explorer who has never tried this tour. The server leaves
  // the offer out for a tour that is not published, for its author and for a buyer who owns it.
  protected readonly trialOffer = computed(() => {
    const trial = this.tour.value()?.trial;
    return trial?.state === 'None' ? trial.offeredFreeKeyPoints : null;
  });

  protected readonly trialLinkText = computed(() => {
    const count = this.trialOffer();
    return `Try for free (${count} ${count === 1 ? 'key point' : 'key points'})`;
  });

  // The server sends the expiry only when the explorer has a trial of this tour.
  protected readonly trialExpiresAt = computed(() => {
    const expiresAt = this.tour.value()?.trial?.expiresAt;
    return expiresAt
      ? new Date(expiresAt).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' })
      : '';
  });

  protected readonly startPending = signal(false);
  protected readonly startError = signal<string | null>(null);

  // A tour starts only from a position. When the server refuses the start, the page asks whether
  // one is set, and if not, offers the map right here.
  protected readonly startRejected = signal(false);
  private readonly userPosition = httpResource<UserPositionDto>(() =>
    this.startRejected() ? '/api/maps/user-positions/me' : undefined,
  );
  // The position set on this page; null until then.
  protected readonly newPosition = signal<MapLocation | null>(null);
  protected readonly positionError = signal<string | null>(null);
  protected readonly needsPosition = computed(() => {
    const failure = this.userPosition.error();
    return (
      this.newPosition() !== null ||
      (failure instanceof HttpErrorResponse && failure.status === 404)
    );
  });

  // An explorer on a trial or with Epic starts the tour here, because the purchased tour details would show
  // the locked key points too. The server refuses anyone without access, so its message is shown.
  protected async startTour(): Promise<void> {
    this.startPending.set(true);
    this.startError.set(null);
    this.startRejected.set(false);
    try {
      await this.tourBrowsing.startTour({ tourId: this.id() });
      this.analytics.record('tour_started', { tour_id: this.id() });
      await this.router.navigate(['/exploration/active']);
    } catch (failure) {
      this.startError.set(serverMessage(failure, 'Could not start the tour.'));
      this.startRejected.set(failure instanceof HttpErrorResponse && failure.status === 400);
      this.activeTour.reload();
    } finally {
      this.startPending.set(false);
    }
  }

  protected async setPosition(position: MapLocation): Promise<void> {
    this.positionError.set(null);
    this.startError.set(null);
    try {
      await this.tourBrowsing.setPosition(position);
      this.newPosition.set(position);
    } catch (failure) {
      this.positionError.set(serverMessage(failure, 'Could not save your position.'));
    }
  }
}
