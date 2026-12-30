import { DecimalPipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { PublishedPartnerCollectionDto } from '../../api/payment-api-types';

@Component({
  selector: 'app-partner-collection-preview',
  imports: [DecimalPipe],
  templateUrl: './partner-collection-preview.html',
  styleUrl: './partner-collection-preview.scss',
})
export class PartnerCollectionPreview {
  readonly collection = input.required<PublishedPartnerCollectionDto>();
  readonly embedded = input(false);
}
