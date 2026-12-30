import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CreatePartnerCampaignDto } from '../api/payment-api-types';

export const PARTNER_CAMPAIGNS_URL = '/api/payment/partner-campaigns';

@Injectable({ providedIn: 'root' })
export class PartnerCampaignAuthoring {
  private readonly http = inject(HttpClient);

  async create(campaign: CreatePartnerCampaignDto): Promise<void> {
    await firstValueFrom(this.http.post<string>(PARTNER_CAMPAIGNS_URL, campaign));
  }

  async end(campaignId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${PARTNER_CAMPAIGNS_URL}/${campaignId}/end`, {}));
  }
}
