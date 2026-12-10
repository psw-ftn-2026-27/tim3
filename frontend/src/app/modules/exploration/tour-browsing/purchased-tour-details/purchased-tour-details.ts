import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LocationMap } from '../../../../shared/map/location-map/location-map';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ActiveTourDto,
  PurchasedTourDetailsDto,
  TourReviewsDto,
} from '../../api/exploration-api-types';
import { TourBrowsing } from '../tour-browsing';
import { TourCard } from '../tour-card/tour-card';
import { TourReviews } from '../tour-reviews/tour-reviews';

@Component({
  selector: 'app-purchased-tour-details',
  imports: [RouterLink, TourCard, LocationMap, TourReviews],
  templateUrl: './purchased-tour-details.html',
  styleUrl: './purchased-tour-details.scss',
})
export class PurchasedTourDetails {
  private readonly tourBrowsing = inject(TourBrowsing);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly tour = httpResource<PurchasedTourDetailsDto>(
    () => '/api/exploration/tours/purchased/' + encodeURIComponent(this.id()),
  );
  // A failure here shows only inside the Reviews card; the rest of the page still works.
  protected readonly reviews = httpResource<TourReviewsDto>(
    () => '/api/exploration/tours/' + encodeURIComponent(this.id()) + '/reviews',
  );
  protected readonly locations = computed(() =>
    (this.tour.value()?.keyPoints ?? []).map((point) => point.location),
  );
  protected readonly errorStatus = computed(() => {
    const error = this.tour.error();
    return error instanceof HttpErrorResponse ? error.status : null;
  });

  // The server knows the tourist's active tour. When it is this one, the page offers to continue
  // it instead of starting; 404 means there is no active tour, so the page offers to start.
  protected readonly activeTour = httpResource<ActiveTourDto>(
    () => '/api/exploration/tour-executions/active',
  );
  protected readonly isActiveTour = computed(
    () => this.activeTour.hasValue() && this.activeTour.value().tourId === this.id(),
  );

  protected readonly startPending = signal(false);
  protected readonly startError = signal<string | null>(null);
  // An active tour and a missing position are both 400, so the server's message tells them
  // apart and the page offers both ways out.
  protected readonly startRejected = signal(false);

  protected async startTour(): Promise<void> {
    this.startPending.set(true);
    this.startError.set(null);
    this.startRejected.set(false);
    try {
      await this.tourBrowsing.startTour({ tourId: this.id() });
      await this.router.navigate(['/exploration/active']);
    } catch (failure) {
      this.startError.set(serverMessage(failure, 'Tura nije mogla da se pokrene.'));
      this.startRejected.set(failure instanceof HttpErrorResponse && failure.status === 400);
    } finally {
      this.startPending.set(false);
    }
  }
}
