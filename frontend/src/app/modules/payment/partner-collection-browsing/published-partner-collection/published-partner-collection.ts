import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PublishedPartnerCollectionDto } from '../../api/payment-api-types';
import { PartnerCollectionPreview } from '../partner-collection-preview/partner-collection-preview';

@Component({
  selector: 'app-published-partner-collection',
  imports: [PartnerCollectionPreview, RouterLink],
  templateUrl: './published-partner-collection.html',
})
export class PublishedPartnerCollection {
  readonly code = input.required<string>();

  protected readonly collection = httpResource<PublishedPartnerCollectionDto>(
    () => `/api/payment/collections/${this.code()}`,
  );
  protected readonly missing = computed(() => {
    const failure = this.collection.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });
}
