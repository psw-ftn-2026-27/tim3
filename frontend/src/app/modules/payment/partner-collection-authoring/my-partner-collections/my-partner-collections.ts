import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { PartnerCollectionSummaryDto, SavePartnerCollectionDto } from '../../api/payment-api-types';
import { WalletPagination } from '../../own-wallet/wallet-pagination/wallet-pagination';
import { PARTNER_COLLECTIONS_URL, PartnerCollectionAuthoring } from '../partner-collection-authoring';
import { PartnerCollectionDetailsForm, partnerCollectionDetailsForm } from '../partner-collection-details-form/partner-collection-details-form';

@Component({
  selector: 'app-my-partner-collections',
  imports: [PartnerCollectionDetailsForm, RouterLink, WalletPagination],
  templateUrl: './my-partner-collections.html',
  styleUrl: './my-partner-collections.scss',
})
export class MyPartnerCollections {
  private readonly authoring = inject(PartnerCollectionAuthoring);
  private readonly router = inject(Router);

  protected readonly page = signal(1);
  protected readonly pageSize = 20;
  protected readonly collections = httpResource<PageResult<PartnerCollectionSummaryDto>>(
    () => `${PARTNER_COLLECTIONS_URL}?page=${this.page()}&pageSize=${this.pageSize}`,
  );
  protected readonly errorStatus = computed(() => {
    const failure = this.collections.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
  protected readonly creating = signal(false);
  private readonly draftDetails = signal({ name: '', description: '' });
  protected readonly draftForm = partnerCollectionDetailsForm(this.draftDetails);
  protected readonly pending = signal(false);
  protected readonly createError = signal<string | null>(null);
  protected readonly confirming = signal<string | null>(null);
  protected readonly withdrawError = signal<{ collectionId: string; message: string } | null>(null);

  protected changePage(page: number): void {
    this.confirming.set(null);
    this.withdrawError.set(null);
    this.page.set(page);
  }

  protected openDraftForm(): void {
    this.createError.set(null);
    this.draftForm().reset({ name: '', description: '' });
    this.creating.set(true);
    focusElement('collection-name');
  }

  protected async createDraft(details: SavePartnerCollectionDto): Promise<void> {
    if (this.pending()) {
      return;
    }

    this.pending.set(true);
    this.createError.set(null);
    try {
      const collectionId = await this.authoring.createDraft(details);
      await this.router.navigate(['/payment/partner-collections', collectionId]);
    } catch (failure) {
      this.createError.set(serverMessage(failure, 'Could not create the collection.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected askToWithdraw(collectionId: string): void {
    this.withdrawError.set(null);
    this.confirming.set(collectionId);
    focusElement(`withdraw-confirmation-${collectionId}`);
  }

  protected async withdraw(collectionId: string): Promise<void> {
    if (this.pending()) {
      return;
    }

    this.pending.set(true);
    this.withdrawError.set(null);
    try {
      await this.authoring.withdraw(collectionId);
      this.confirming.set(null);
      this.collections.reload();
    } catch (failure) {
      this.withdrawError.set({
        collectionId,
        message: serverMessage(failure, 'Could not withdraw the collection.'),
      });
    } finally {
      this.pending.set(false);
    }
  }
}
