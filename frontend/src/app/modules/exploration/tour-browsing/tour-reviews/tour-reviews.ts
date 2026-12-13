import { Component, computed, input, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { ReviewDto, TourReviewsDto } from '../../api/exploration-api-types';

@Component({
  imports: [FormField],
  selector: 'app-tour-reviews',
  styleUrl: './tour-reviews.scss',
  templateUrl: './tour-reviews.html',
})
export class TourReviews {
  readonly reviews = input.required<TourReviewsDto>();

  // The chosen order of the list; the summary above it does not change with it.
  private readonly model = signal({ sort: 'newest' });

  protected readonly form = form(this.model);

  protected readonly averageText = computed(() => this.reviews().averageRating?.toFixed(1) ?? '');

  // Five rows from 5 down to 1, each with its share of all reviews as the bar's width.
  protected readonly distribution = computed(() => {
    const total = this.reviews().reviewCount;
    return [...this.reviews().ratingCounts]
      .sort((a, b) => b.rating - a.rating)
      .map((row) => ({ ...row, percent: total === 0 ? 0 : (row.count / total) * 100 }));
  });

  // The list is sorted here, without a new request. Newest and Oldest use the creation time,
  // and reviews with the same rating stand from the newest to the oldest.
  protected readonly sortedReviews = computed<ReviewDto[]>(() => {
    const created = (review: ReviewDto) => Date.parse(review.createdAt);
    const newestFirst = (a: ReviewDto, b: ReviewDto) => created(b) - created(a);
    const list = [...this.reviews().reviews];
    switch (this.model().sort) {
      case 'oldest':
        return list.sort((a, b) => created(a) - created(b));
      case 'highest':
        return list.sort((a, b) => b.rating - a.rating || newestFirst(a, b));
      case 'lowest':
        return list.sort((a, b) => a.rating - b.rating || newestFirst(a, b));
      default:
        return list.sort(newestFirst);
    }
  });

  // "10 Dec 2026, 18:42"
  protected when(iso: string): string {
    return new Date(iso).toLocaleString('en-GB', {
      day: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
      month: 'short',
      year: 'numeric',
    });
  }

  protected percent(value: number): string {
    return `${Math.round(value)}%`;
  }
}
