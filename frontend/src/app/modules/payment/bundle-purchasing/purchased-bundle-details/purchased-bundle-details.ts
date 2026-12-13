import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { PurchasedBundleDetailsDto } from '../../api/payment-api-types';

@Component({
  selector: 'app-purchased-bundle-details',
  imports: [DatePipe, DecimalPipe, RouterLink],
  templateUrl: './purchased-bundle-details.html',
  styleUrl: './purchased-bundle-details.scss',
})
export class PurchasedBundleDetails {
  readonly bundleId = input.required<string>();

  protected readonly purchase = httpResource<PurchasedBundleDetailsDto>(
    () => `/api/payment/bundles/purchased/${encodeURIComponent(this.bundleId())}`,
  );

  protected readonly errorStatus = computed(() => {
    const failure = this.purchase.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
  protected readonly errorMessage = computed(() =>
    serverMessage(this.purchase.error(), 'Could not load this purchase. Try again in a moment.'),
  );
}
