import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { BundlePreviewDto } from '../../api/payment-api-types';

@Component({
  selector: 'app-bundle-preview',
  imports: [DecimalPipe, RouterLink],
  templateUrl: './bundle-preview.html',
  styleUrl: './bundle-preview.scss',
})
export class BundlePreview {
  readonly bundleId = input.required<string>();

  protected readonly preview = httpResource<BundlePreviewDto>(
    () => `/api/payment/bundles/${encodeURIComponent(this.bundleId())}`,
  );

  protected readonly errorStatus = computed(() => {
    const failure = this.preview.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
  protected readonly errorMessage = computed(() =>
    serverMessage(this.preview.error(), 'Could not load this bundle. Try again in a moment.'),
  );
}
