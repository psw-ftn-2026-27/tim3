import { DecimalPipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BundleSummaryDto } from '../../api/payment-api-types';

@Component({
  selector: 'app-bundle-catalog-card',
  imports: [DecimalPipe, RouterLink],
  templateUrl: './bundle-catalog-card.html',
  styleUrl: './bundle-catalog-card.scss',
})
export class BundleCatalogCard {
  readonly bundle = input.required<BundleSummaryDto>();
}
