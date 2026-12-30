import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { PartnerCampaignDto } from '../../api/payment-api-types';
import { WalletPagination } from '../../own-wallet/wallet-pagination/wallet-pagination';
import { PartnerCampaignCard } from '../partner-campaign-card/partner-campaign-card';
import { PARTNER_CAMPAIGNS_URL, PartnerCampaignAuthoring } from '../partner-campaign-authoring';

@Component({
  selector: 'app-partner-campaigns',
  imports: [PartnerCampaignCard, RouterLink, WalletPagination],
  templateUrl: './partner-campaigns.html',
  styleUrl: './partner-campaigns.scss',
})
export class PartnerCampaigns {
  private readonly authoring = inject(PartnerCampaignAuthoring);

  protected readonly page = signal(1);
  protected readonly pageSize = 20;
  protected readonly confirmationId = signal<string | null>(null);
  protected readonly endError = signal<{ campaignId: string; message: string } | null>(null);
  protected readonly pending = signal(false);

  protected readonly campaigns = httpResource<PageResult<PartnerCampaignDto>>(
    () => `${PARTNER_CAMPAIGNS_URL}?page=${this.page()}&pageSize=${this.pageSize}`,
  );
  protected readonly errorStatus = computed(() => {
    const failure = this.campaigns.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected changePage(page: number): void {
    this.confirmationId.set(null);
    this.endError.set(null);
    this.page.set(page);
  }

  protected askToEnd(campaignId: string): void {
    this.endError.set(null);
    this.confirmationId.set(campaignId);
    focusElement(`end-campaign-confirmation-${campaignId}`);
  }

  protected cancelEnd(campaignId: string): void {
    this.confirmationId.set(null);
    this.endError.set(null);
    focusElement(`end-campaign-action-${campaignId}`);
  }

  protected async end(campaignId: string): Promise<void> {
    if (this.pending()) {
      return;
    }

    this.pending.set(true);
    this.endError.set(null);
    try {
      await this.authoring.end(campaignId);
      this.confirmationId.set(null);
      this.campaigns.reload();
    } catch (failure) {
      this.endError.set({
        campaignId,
        message: serverMessage(failure, 'Could not end the campaign.'),
      });
    } finally {
      this.pending.set(false);
    }
  }
}
