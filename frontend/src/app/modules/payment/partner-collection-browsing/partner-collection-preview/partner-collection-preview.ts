import { DecimalPipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  PartnerCollectionRecommendationDto,
  PublishedPartnerCollectionDto,
} from '../../api/payment-api-types';

@Component({
  selector: 'app-partner-collection-preview',
  imports: [DecimalPipe, RouterLink],
  templateUrl: './partner-collection-preview.html',
  styleUrl: './partner-collection-preview.scss',
})
export class PartnerCollectionPreview {
  readonly collection = input.required<PublishedPartnerCollectionDto>();
  readonly embedded = input(false);
  readonly loginReturnUrl = input<string | null>(null);
  readonly canAddToCart = input(false);
  readonly pendingProductId = input<string | null>(null);

  readonly addToCart = output<PartnerCollectionRecommendationDto>();
}
