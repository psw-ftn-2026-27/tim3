import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { BundleSummaryDto } from '../../api/payment-api-types';
import { PaymentNavigation } from '../../own-wallet/payment-navigation/payment-navigation';
import { WalletPagination } from '../../own-wallet/wallet-pagination/wallet-pagination';
import { BUNDLE_AUTHORING_URL, BundleAuthoring } from '../bundle-authoring';
import { BundleAction, BundleCard } from '../bundle-card/bundle-card';

@Component({
  selector: 'app-my-bundles',
  imports: [BundleCard, PaymentNavigation, RouterLink, WalletPagination],
  templateUrl: './my-bundles.html',
  styleUrl: './my-bundles.scss',
})
export class MyBundles {
  private readonly authoring = inject(BundleAuthoring);

  readonly draftSaved = input<string>();
  protected readonly showSavedMessage = signal(true);
  protected readonly page = signal(1);
  protected readonly pageSize = 20;
  protected readonly confirmation = signal<{ bundleId: string; action: BundleAction } | null>(null);
  protected readonly actionError = signal<{ bundleId: string; message: string } | null>(null);
  protected readonly pending = signal(false);

  protected readonly bundles = httpResource<PageResult<BundleSummaryDto>>(
    () => `${BUNDLE_AUTHORING_URL}?page=${this.page()}&pageSize=${this.pageSize}`,
  );
  protected readonly errorStatus = computed(() => {
    const failure = this.bundles.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected changePage(page: number): void {
    this.confirmation.set(null);
    this.actionError.set(null);
    this.page.set(page);
  }

  protected ask(bundleId: string, action: BundleAction): void {
    this.showSavedMessage.set(false);
    this.actionError.set(null);
    this.confirmation.set({ bundleId, action });
  }

  protected async run(bundleId: string, action: BundleAction): Promise<void> {
    if (this.pending()) {
      return;
    }

    this.pending.set(true);
    this.actionError.set(null);
    try {
      switch (action) {
        case 'Publish':
          await this.authoring.publish(bundleId);
          break;
        case 'Delete':
          await this.authoring.delete(bundleId);
          break;
        case 'Archive':
          await this.authoring.archive(bundleId);
          break;
      }

      this.confirmation.set(null);
      if (action === 'Delete' && this.page() > 1 && this.bundles.value()?.items.length === 1) {
        this.changePage(this.page() - 1);
      } else {
        this.bundles.reload();
      }
    } catch (failure) {
      this.actionError.set({
        bundleId,
        message: serverMessage(failure, `Could not ${action.toLowerCase()} the bundle.`),
      });
    } finally {
      this.pending.set(false);
    }
  }
}
