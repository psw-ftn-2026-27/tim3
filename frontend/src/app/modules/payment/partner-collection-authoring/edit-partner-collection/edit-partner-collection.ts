import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  MovePartnerRecommendationDto,
  PartnerCollectionDto,
  PartnerOfferDto,
  SavePartnerCollectionDto,
} from '../../api/payment-api-types';
import { WalletPagination } from '../../own-wallet/wallet-pagination/wallet-pagination';
import { PartnerCollectionPreview } from '../../partner-collection-browsing/partner-collection-preview/partner-collection-preview';
import { PARTNER_COLLECTIONS_URL, PartnerCollectionAuthoring } from '../partner-collection-authoring';
import { PartnerCollectionDetailsForm, partnerCollectionDetailsForm } from '../partner-collection-details-form/partner-collection-details-form';

interface CollectionCommandError {
  action: 'details' | 'offer' | 'recommendation' | 'publish';
  productId?: string;
  message: string;
}

@Component({
  selector: 'app-edit-partner-collection',
  imports: [DecimalPipe, FormField, PartnerCollectionDetailsForm, PartnerCollectionPreview, RouterLink, WalletPagination],
  templateUrl: './edit-partner-collection.html',
  styleUrl: './edit-partner-collection.scss',
})
export class EditPartnerCollection {
  private readonly authoring = inject(PartnerCollectionAuthoring);

  readonly collectionId = input.required<string>();

  protected readonly origin = location.origin;
  protected readonly collection = httpResource<PartnerCollectionDto>(
    () => `${PARTNER_COLLECTIONS_URL}/${this.collectionId()}`,
  );
  protected readonly errorStatus = computed(() => {
    const failure = this.collection.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
  protected readonly editingDetails = signal(false);
  private readonly details = signal({ name: '', description: '' });
  protected readonly detailsForm = partnerCollectionDetailsForm(this.details);
  protected readonly pending = signal(false);
  protected readonly disabled = computed(() => this.pending() || this.collection.isLoading());
  protected readonly commandError = signal<CollectionCommandError | null>(null);
  protected readonly selectedIds = computed(() =>
    this.collection.hasValue()
      ? this.collection.value().recommendations.map((tour) => tour.productId)
      : [],
  );

  private readonly searchInput = signal({ search: '', sortByCommission: false });
  protected readonly searchForm = form(this.searchInput);
  protected readonly filters = signal(this.searchInput());
  protected readonly page = signal(1);
  protected readonly pageSize = 10;
  protected readonly offers = httpResource<PageResult<PartnerOfferDto>>(() => {
    if (!this.collection.hasValue() || this.collection.value().status === 'Withdrawn') {
      return undefined;
    }

    const { search, sortByCommission } = this.filters();
    return `${PARTNER_COLLECTIONS_URL}/offers?search=${encodeURIComponent(search)}&sortByCommission=${sortByCommission}&page=${this.page()}&pageSize=${this.pageSize}`;
  });

  protected startEditingDetails({ name, description }: SavePartnerCollectionDto): void {
    this.commandError.set(null);
    this.detailsForm().reset({ name, description });
    this.editingDetails.set(true);
    focusElement('collection-name');
  }

  protected applySearch(event: Event): void {
    event.preventDefault();
    const { search, sortByCommission } = this.searchInput();
    this.commandError.set(null);
    this.page.set(1);
    this.filters.set({ search: search.trim(), sortByCommission });
  }

  protected changePage(page: number): void {
    this.commandError.set(null);
    this.page.set(page);
  }

  protected async saveDetails(details: SavePartnerCollectionDto): Promise<void> {
    const saved = await this.changeCollection(
      () => this.authoring.updateDetails(this.collectionId(), details),
      { action: 'details', message: 'Could not save the collection details.' },
    );
    if (saved) {
      this.editingDetails.set(false);
    }
  }

  protected async add(offer: PartnerOfferDto): Promise<void> {
    await this.changeCollection(
      () => this.authoring.add(this.collectionId(), {
        productId: offer.productId,
        campaignId: offer.campaignId,
      }),
      { action: 'offer', productId: offer.productId, message: 'Could not add this recommendation.' },
    );
  }

  protected async remove(productId: string): Promise<void> {
    await this.changeCollection(
      () => this.authoring.remove(this.collectionId(), productId),
      { action: 'recommendation', productId, message: 'Could not remove this recommendation.' },
    );
  }

  protected async move(productId: string, direction: MovePartnerRecommendationDto['direction']): Promise<void> {
    await this.changeCollection(
      () => this.authoring.move(this.collectionId(), productId, { direction }),
      { action: 'recommendation', productId, message: 'Could not move this recommendation.' },
    );
  }

  protected async publish(): Promise<void> {
    await this.changeCollection(
      () => this.authoring.publish(this.collectionId()),
      { action: 'publish', message: 'Could not publish the collection.' },
    );
  }

  private async changeCollection(command: () => Promise<void>, error: CollectionCommandError): Promise<boolean> {
    if (this.disabled()) {
      return false;
    }

    this.pending.set(true);
    this.commandError.set(null);
    try {
      await command();
      this.collection.reload();
      return true;
    } catch (failure) {
      this.commandError.set({ ...error, message: serverMessage(failure, error.message) });
      return false;
    } finally {
      this.pending.set(false);
    }
  }
}
