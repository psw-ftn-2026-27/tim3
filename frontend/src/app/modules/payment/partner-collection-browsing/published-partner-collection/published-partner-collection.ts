import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  PartnerCollectionRecommendationDto,
  PublishedPartnerCollectionDto,
} from '../../api/payment-api-types';
import { PartnerCollectionBrowsing } from '../partner-collection-browsing';
import { PartnerCollectionPreview } from '../partner-collection-preview/partner-collection-preview';

@Component({
  selector: 'app-published-partner-collection',
  imports: [PartnerCollectionPreview, RouterLink],
  templateUrl: './published-partner-collection.html',
})
export class PublishedPartnerCollection {
  private readonly browsing = inject(PartnerCollectionBrowsing);
  protected readonly auth = inject(Auth);

  readonly code = input.required<string>();

  protected readonly canBuy = computed(() => this.auth.user()?.roles.includes('explorer') ?? false);
  protected readonly pendingProductId = signal<string | null>(null);
  protected readonly addNotice = signal<{
    collectionCode: string;
    inCart: boolean;
    message: string;
  } | null>(null);
  protected readonly collection = httpResource<PublishedPartnerCollectionDto>(
    () => `/api/payment/collections/${this.code()}`,
  );
  protected readonly missing = computed(() => {
    const failure = this.collection.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });

  protected get returnUrl(): string {
    return location.pathname + location.search + location.hash;
  }

  protected async addToCart(tour: PartnerCollectionRecommendationDto): Promise<void> {
    if (!this.canBuy() || this.pendingProductId() !== null) {
      return;
    }
    const collectionCode = this.code();
    this.pendingProductId.set(tour.productId);
    this.addNotice.set(null);
    try {
      await this.browsing.addRecommendedTour({ collectionCode, productId: tour.productId });
      this.addNotice.set({ collectionCode, inCart: true, message: `${tour.name} added to your cart.` });
    } catch (error) {
      const detail = serverMessage(error, 'Could not add the tour to your cart.');
      const inCart = detail === 'The tour is already in the cart.' || detail === 'The product is already in the cart.';
      this.addNotice.set({
        collectionCode,
        inCart,
        message: inCart ? `${tour.name} is already in your cart.` : detail,
      });
    } finally {
      if (this.code() === collectionCode) {
        this.collection.reload();
      }
      this.pendingProductId.set(null);
    }
  }
}
