import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { PartnerCampaignDto } from '../../api/payment-api-types';

@Component({
  selector: 'app-partner-campaign-card',
  imports: [DatePipe],
  templateUrl: './partner-campaign-card.html',
  styleUrl: './partner-campaign-card.scss',
})
export class PartnerCampaignCard {
  readonly campaign = input.required<PartnerCampaignDto>();
  readonly confirming = input(false);
  readonly disabled = input(false);
  readonly error = input<string | null>(null);

  readonly askToEnd = output<void>();
  readonly cancelEnd = output<void>();
  readonly confirmEnd = output<void>();
}
