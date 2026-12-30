import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { FormField, form, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { AuthorPartnerSalesAnalyticsDto, PartnerCampaignDto } from '../../api/payment-api-types';
import { WalletPagination } from '../../own-wallet/wallet-pagination/wallet-pagination';
import { PARTNER_CAMPAIGNS_URL } from '../../partner-campaign-authoring/partner-campaign-authoring';
import { PartnerSalesChart } from '../partner-sales-chart/partner-sales-chart';

function initialFilters() {
  const today = new Date();
  const firstDay = new Date(today);
  firstDay.setUTCDate(firstDay.getUTCDate() - 29);
  return {
    from: firstDay.toISOString().slice(0, 10),
    to: today.toISOString().slice(0, 10),
    campaignId: '',
  };
}

@Component({
  selector: 'app-author-partner-sales-analytics',
  imports: [DecimalPipe, FormField, PartnerSalesChart, RouterLink, WalletPagination],
  templateUrl: './author-partner-sales-analytics.html',
  styleUrl: './author-partner-sales-analytics.scss',
})
export class AuthorPartnerSalesAnalytics {
  private readonly draft = signal(initialFilters());
  protected readonly applied = signal(this.draft());
  protected readonly filters = form(this.draft, (path) => {
    required(path.from, { message: 'Choose a start date.' });
    required(path.to, { message: 'Choose an end date.' });
    validate(path.to, ({ value, valueOf }) => {
      const from = valueOf(path.from);
      const to = value();
      return from && to && from > to
        ? { kind: 'dateRange', message: 'The end date must be on or after the start date.' }
        : null;
    });
  });

  protected readonly campaignPage = signal(1);
  protected readonly pageSize = 20;
  private readonly retainedCampaign = signal<PartnerCampaignDto | null>(null);
  protected readonly campaigns = httpResource<PageResult<PartnerCampaignDto>>(
    () => `${PARTNER_CAMPAIGNS_URL}?page=${this.campaignPage()}&pageSize=${this.pageSize}`,
  );
  protected readonly campaignOptions = computed(() => {
    const current = this.campaigns.hasValue() ? this.campaigns.value().items : [];
    const retained = this.retainedCampaign();
    if (retained?.id === this.draft().campaignId && !current.some(({ id }) => id === retained.id)) {
      return [retained, ...current];
    }
    return current;
  });

  protected readonly report = httpResource<AuthorPartnerSalesAnalyticsDto>(() => {
    const { from, to, campaignId } = this.applied();
    const params = new URLSearchParams({ from, to });
    if (campaignId) {
      params.set('campaignId', campaignId);
    }
    return `${PARTNER_CAMPAIGNS_URL}/analytics?${params}`;
  });
  protected readonly errorStatus = computed(() => {
    const failure = this.report.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected changeCampaignPage(page: number): void {
    const selected = this.campaignOptions().find(({ id }) => id === this.draft().campaignId);
    this.retainedCampaign.set(selected ?? null);
    this.campaignPage.set(page);
  }

  protected apply(event: Event): void {
    event.preventDefault();
    if (this.filters().invalid()) {
      return;
    }

    const { from, to, campaignId } = this.draft();
    const previous = this.applied();
    if (from === previous.from && to === previous.to && campaignId === previous.campaignId) {
      this.report.reload();
      return;
    }
    this.applied.set({ from, to, campaignId });
  }
}
