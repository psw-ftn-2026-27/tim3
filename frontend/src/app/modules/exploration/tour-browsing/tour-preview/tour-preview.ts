import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { serverMessage } from '../../../../shared/util/server-message';
import { TourPreviewDto, TourReviewsDto } from '../../api/exploration-api-types';
import { TourBrowsing } from '../tour-browsing';
import { TourReviews } from '../tour-reviews/tour-reviews';

@Component({
  imports: [LocationMap, RouterLink, TourReviews],
  selector: 'app-tour-preview',
  styleUrl: './tour-preview.scss',
  templateUrl: './tour-preview.html',
})
export class TourPreview {
  private readonly auth = inject(Auth);
  private readonly tourBrowsing = inject(TourBrowsing);
  private readonly router = inject(Router);
  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  readonly id = input.required<string>();

  protected readonly tour = httpResource<TourPreviewDto>(
    () => `/api/exploration/tours/${this.id()}`,
  );

  // A failure here shows only inside the Reviews card; the rest of the page still works.
  protected readonly reviews = httpResource<TourReviewsDto>(
    () => `/api/exploration/tours/${this.id()}/reviews`,
  );

  protected readonly tourErrorStatus = computed(() => {
    const failure = this.tour.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The server sends only the key points visible without purchase, so every one gets a pin.
  protected readonly locations = computed<MapLocation[]>(() =>
    (this.tour.value()?.keyPoints ?? []).map((point) => point.location),
  );

  // The stored length of the whole tour; 0 means it was never measured.
  protected readonly lengthText = computed(() => {
    const length = this.tour.value()?.length;
    if (length === undefined || length.kilometres === 0) {
      return 'Length not measured yet';
    }
    return length.isStraightLine
      ? `about ${length.kilometres.toFixed(2)} km (straight line)`
      : `${length.kilometres.toFixed(2)} km`;
  });

  // The trial link is shown only to an explorer who has never tried this tour. The server leaves
  // the offer out for a tour that is not published, for its author and for a buyer who owns it.
  protected readonly trialOffer = computed(() => {
    const trial = this.tour.value()?.trial;
    return trial?.state === 'None' ? trial.offeredFreeKeyPoints : null;
  });

  // At most three key points are free: 1 tačka, 2 tačke, 3 tačke.
  protected readonly trialLinkText = computed(() => {
    const count = this.trialOffer();
    return `Probaj besplatno (${count} ${count === 1 ? 'tačka' : 'tačke'})`;
  });

  // The server sends the expiry only when the explorer has a trial of this tour.
  protected readonly trialExpiresAt = computed(() => {
    const expiresAt = this.tour.value()?.trial?.expiresAt;
    return expiresAt ? new Date(expiresAt).toLocaleString('sr-RS') : '';
  });

  protected readonly startPending = signal(false);
  protected readonly startError = signal<string | null>(null);

  // An explorer on a trial starts the tour here, because the purchased tour details would show
  // the locked key points too. The server refuses anyone without access, so its message is shown.
  protected async startTour(): Promise<void> {
    this.startPending.set(true);
    this.startError.set(null);
    try {
      await this.tourBrowsing.startTour({ tourId: this.id() });
      await this.router.navigate(['/exploration/active']);
    } catch (failure) {
      this.startError.set(serverMessage(failure, 'Tura nije mogla da se pokrene.'));
    } finally {
      this.startPending.set(false);
    }
  }
}
