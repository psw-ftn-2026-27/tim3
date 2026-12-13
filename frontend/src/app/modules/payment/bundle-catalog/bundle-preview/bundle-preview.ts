import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { serverMessage } from '../../../../shared/util/server-message';
import { BundlePreviewDto } from '../../api/payment-api-types';
import { BundleCatalog } from '../bundle-catalog';

@Component({
  selector: 'app-bundle-preview',
  imports: [DecimalPipe, RouterLink],
  templateUrl: './bundle-preview.html',
  styleUrl: './bundle-preview.scss',
})
export class BundlePreview {
  private readonly auth = inject(Auth);
  private readonly catalog = inject(BundleCatalog);

  readonly bundleId = input.required<string>();

  protected readonly canBuy = computed(() => this.auth.user()?.roles.includes('explorer') ?? false);
  protected readonly adding = signal(false);
  protected readonly addedProductId = signal<string | null>(null);
  protected readonly addError = signal<{ productId: string; message: string } | null>(null);

  protected readonly preview = httpResource<BundlePreviewDto>(
    () => `/api/payment/bundles/${encodeURIComponent(this.bundleId())}`,
  );

  protected readonly ownedTourIds = computed(
    () => new Set(this.preview.hasValue() ? this.preview.value().ownedTourIds : []),
  );

  protected readonly errorStatus = computed(() => {
    const failure = this.preview.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
  protected readonly errorMessage = computed(() =>
    serverMessage(this.preview.error(), 'Could not load this bundle. Try again in a moment.'),
  );

  protected async addToCart(details: BundlePreviewDto): Promise<void> {
    if (!this.canBuy() || this.adding() || details.isPurchased) {
      return;
    }
    this.adding.set(true);
    this.addError.set(null);
    try {
      await this.catalog.addToCart(details.productId);
      this.addedProductId.set(details.productId);
      this.preview.reload();
    } catch (error) {
      this.addError.set({
        productId: details.productId,
        message: serverMessage(error, 'Could not add the bundle to your cart.'),
      });
    } finally {
      this.adding.set(false);
    }
  }
}
