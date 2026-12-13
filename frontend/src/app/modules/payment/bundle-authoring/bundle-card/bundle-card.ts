import { DecimalPipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BundleSummaryDto } from '../../api/payment-api-types';

export type BundleAction = 'Publish' | 'Delete' | 'Archive';

@Component({
  selector: 'app-bundle-card',
  imports: [DecimalPipe, RouterLink],
  templateUrl: './bundle-card.html',
  styleUrl: './bundle-card.scss',
})
export class BundleCard {
  readonly bundle = input.required<BundleSummaryDto>();
  readonly confirmation = input<BundleAction | null>(null);
  readonly disabled = input(false);
  readonly error = input<string | null>(null);
  readonly ask = output<BundleAction>();
  readonly confirm = output<BundleAction>();
  readonly cancelConfirmation = output<void>();
}
