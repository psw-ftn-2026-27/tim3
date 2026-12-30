import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { FormField, form, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { PartnerCollectionSummaryDto, PartnerPerformanceDto } from '../../api/payment-api-types';
import { WalletPagination } from '../../own-wallet/wallet-pagination/wallet-pagination';
import { PARTNER_COLLECTIONS_URL } from '../../partner-collection-authoring/partner-collection-authoring';

function initialFilters() {
  const today = new Date();
  const firstDay = new Date(today);
  firstDay.setUTCDate(firstDay.getUTCDate() - 29);
  return {
    from: firstDay.toISOString().slice(0, 10),
    to: today.toISOString().slice(0, 10),
    collectionId: '',
  };
}

@Component({
  selector: 'app-partner-performance-analytics',
  imports: [DecimalPipe, FormField, RouterLink, WalletPagination],
  templateUrl: './partner-performance-analytics.html',
  styleUrl: './partner-performance-analytics.scss',
})
export class PartnerPerformanceAnalytics {
  private readonly draft = signal(initialFilters());
  protected readonly applied = signal({ ...this.draft(), page: 1 });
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

  protected readonly collectionPage = signal(1);
  protected readonly pageSize = 20;
  private readonly retainedCollection = signal<PartnerCollectionSummaryDto | null>(null);
  protected readonly collections = httpResource<PageResult<PartnerCollectionSummaryDto>>(
    () => `${PARTNER_COLLECTIONS_URL}?page=${this.collectionPage()}&pageSize=${this.pageSize}`,
  );
  protected readonly collectionOptions = computed(() => {
    const current = this.collections.hasValue() ? this.collections.value().items : [];
    const retained = this.retainedCollection();
    if (retained?.id === this.draft().collectionId && !current.some(({ id }) => id === retained.id)) {
      return [retained, ...current];
    }
    return current;
  });

  protected readonly report = httpResource<PartnerPerformanceDto>(() => {
    const { from, to, collectionId, page } = this.applied();
    const params = new URLSearchParams({ from, to, page: String(page), pageSize: String(this.pageSize) });
    if (collectionId) {
      params.set('collectionId', collectionId);
    }
    return `${PARTNER_COLLECTIONS_URL}/analytics?${params}`;
  });
  protected readonly errorStatus = computed(() => {
    const failure = this.report.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected changeCollectionPage(page: number): void {
    const selected = this.collectionOptions().find(({ id }) => id === this.draft().collectionId);
    this.retainedCollection.set(selected ?? null);
    this.collectionPage.set(page);
  }

  protected changeReportPage(page: number): void {
    this.applied.update((query) => ({ ...query, page }));
  }

  protected apply(event: Event): void {
    event.preventDefault();
    if (this.filters().invalid()) {
      return;
    }

    const { from, to, collectionId } = this.draft();
    const previous = this.applied();
    if (from === previous.from && to === previous.to && collectionId === previous.collectionId && previous.page === 1) {
      this.report.reload();
      return;
    }
    this.applied.set({ from, to, collectionId, page: 1 });
  }
}
