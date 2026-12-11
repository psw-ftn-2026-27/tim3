import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { ImagePicker } from '../../../../shared/images/image-picker/image-picker';
import { ImageUploading } from '../../../../shared/images/image-uploading';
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
  imports: [RouterLink, TourCard, LocationMap, TourReviews, FormField, ImagePicker],
  templateUrl: './purchased-tour-details.html',
  styleUrl: './purchased-tour-details.scss',
})
export class PurchasedTourDetails {
  private readonly tourBrowsing = inject(TourBrowsing);
  private readonly imageUploading = inject(ImageUploading);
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
      await this.router.navigate(['/exploration/active']);
    } catch (failure) {
      this.startError.set(serverMessage(failure, 'Tura nije mogla da se pokrene.'));
      this.startRejected.set(failure instanceof HttpErrorResponse && failure.status === 400);
    } finally {
      this.startPending.set(false);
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
  }

  protected cancelReview(): void {
    this.reviewFormOpen.set(false);
  }

  // A chosen file is not one of the review's images yet; it only turns on Upload.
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
