import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { Analytics } from '../../../../shared/analytics/analytics';
import { UserPositionDto } from '../../../../shared/api/maps';
import { ImagePicker } from '../../../../shared/images/image-picker/image-picker';
import { ImageUploading } from '../../../../shared/images/image-uploading';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ActiveTourDto,
  AssessmentResultDto,
  PurchasedTourDetailsDto,
  TourReviewsDto,
  VisitSlotInputDto,
} from '../../api/exploration-api-types';
import { SlotAssessment } from '../slot-assessment/slot-assessment';
import { StartPosition } from '../start-position/start-position';
import { TourBrowsing } from '../tour-browsing';
import { TourFacts } from '../tour-facts/tour-facts';
import { TourReviews } from '../tour-reviews/tour-reviews';

@Component({
  selector: 'app-purchased-tour-details',
  imports: [
    RouterLink,
    StartPosition,
    TourFacts,
    LocationMap,
    SlotAssessment,
    TourReviews,
    FormField,
    ImagePicker,
  ],
  templateUrl: './purchased-tour-details.html',
  styleUrl: './purchased-tour-details.scss',
})
export class PurchasedTourDetails {
  private readonly tourBrowsing = inject(TourBrowsing);
  private readonly imageUploading = inject(ImageUploading);
  private readonly router = inject(Router);
  private readonly analytics = inject(Analytics);

  readonly id = input.required<string>();

  protected readonly tour = httpResource<PurchasedTourDetailsDto>(
    () => '/api/exploration/tours/purchased/' + encodeURIComponent(this.id()),
  );
  // A failure here shows only inside the Reviews card; the rest of the page still works.
  protected readonly reviews = httpResource<TourReviewsDto>(
    () => '/api/exploration/tours/' + encodeURIComponent(this.id()) + '/reviews',
  );

  // The chosen visit; null until the day, the departure and the transport mode are all chosen, so
  // the forecast is not asked for before that. A failure shows only inside this section.
  protected readonly slot = signal<VisitSlotInputDto | null>(null);
  protected readonly assessment = httpResource<AssessmentResultDto>(() => {
    const slot = this.slot();
    return slot === null
      ? undefined
      : {
          url: '/api/exploration/tours/' + encodeURIComponent(this.id()) + '/slot-assessment',
          params: { transport: slot.transport, departure: slot.departure },
        };
  });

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

  // The tourist's own review of this tour, or null while there is none. The list marks it, so
  // the page knows whether to offer writing a review or editing it without asking again.
  protected readonly myReview = computed(
    () => this.reviews.value()?.reviews.find((review) => review.isMine) ?? null,
  );

  // A radio button gives its value as text, so the model holds the chosen rating as text, and
  // '' while none is chosen.
  protected readonly reviewForm = form(signal(EMPTY_REVIEW), (path) => {
    required(path.rating, { message: 'Choose a rating.' });
    required(path.comment, { message: 'Comment is required.' });
  });

  protected readonly reviewFormOpen = signal(false);
  protected readonly reviewPending = signal(false);
  protected readonly reviewError = signal<string | null>(null);
  protected readonly reviewSuccess = signal<string | null>(null);

  protected readonly selectedImage = signal<File | null>(null);
  protected readonly uploading = signal(false);
  protected readonly imageError = signal<string | null>(null);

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

  // Opens an empty form, or, when the tourist already has a review, one filled with it.
  protected openReviewForm(): void {
    const mine = this.myReview();
    this.reviewError.set(null);
    this.reviewSuccess.set(null);
    this.selectedImage.set(null);
    this.imageError.set(null);
    this.reviewForm().reset(
      mine === null
        ? EMPTY_REVIEW
        : { rating: String(mine.rating), comment: mine.comment, images: [...mine.images] },
    );
    this.reviewFormOpen.set(true);
    // The form is on the page only after the next render.
    requestAnimationFrame(() => document.getElementById('review-rating')?.focus());
  }

  protected cancelReview(): void {
    this.reviewFormOpen.set(false);
  }

  // The picker sends a chosen image at once (sendOnChoose).
  protected selectImage(file: File | null): void {
    this.imageError.set(null);
    this.selectedImage.set(file);
  }

  // Every successful upload adds its address to the review's images.
  protected async sendImage(): Promise<void> {
    const file = this.selectedImage();
    if (file === null) {
      return;
    }
    this.uploading.set(true);
    this.imageError.set(null);
    try {
      const saved = await this.imageUploading.upload(file);
      this.reviewForm.images().value.update((images) => [...images, saved.address]);
      this.selectedImage.set(null);
    } catch (failure) {
      this.imageError.set(serverMessage(failure, 'Could not upload the image.'));
    } finally {
      this.uploading.set(false);
    }
  }

  protected removeImage(index: number): void {
    this.reviewForm.images().value.update((images) => images.filter((_, i) => i !== index));
  }

  // The server checks the purchase, the progress and the last activity only now, so a rejected
  // review keeps the form open and filled, with the server's reason at its top.
  protected async submitReview(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.reviewForm().valid() || this.uploading() || this.reviewPending()) {
      return;
    }
    const editing = this.myReview() !== null;
    const dto = {
      rating: Number(this.reviewForm.rating().value()),
      comment: this.reviewForm.comment().value(),
      images: this.reviewForm.images().value(),
    };
    this.reviewPending.set(true);
    this.reviewError.set(null);
    try {
      if (editing) {
        await this.tourBrowsing.editReview(this.id(), dto);
      } else {
        await this.tourBrowsing.writeReview(this.id(), dto);
      }
      this.reviewFormOpen.set(false);
      this.reviews.reload();
      this.reviewSuccess.set(editing ? 'Review updated.' : 'Review saved.');
    } catch (failure) {
      this.reviewError.set(serverMessage(failure, 'Could not save the review.'));
    } finally {
      this.reviewPending.set(false);
    }
  }
}

const EMPTY_REVIEW = {
  rating: '',
  comment: '',
  images: [] as string[],
};
