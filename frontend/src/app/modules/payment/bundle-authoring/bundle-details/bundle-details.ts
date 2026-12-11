import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BundleDetailsDto } from '../../api/payment-api-types';
import { BUNDLE_AUTHORING_URL } from '../bundle-authoring';

@Component({
  selector: 'app-bundle-details',
  imports: [DecimalPipe, RouterLink],
  templateUrl: './bundle-details.html',
  styleUrl: './bundle-details.scss',
})
export class BundleDetails {
  readonly bundleId = input.required<string>();
  protected readonly details = httpResource<BundleDetailsDto>(
    () => `${BUNDLE_AUTHORING_URL}/${this.bundleId()}`,
  );
  protected readonly errorStatus = computed(() => {
    const failure = this.details.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
}
