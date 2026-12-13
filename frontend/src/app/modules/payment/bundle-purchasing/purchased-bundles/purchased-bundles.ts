import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { PurchasedBundleDto } from '../../api/payment-api-types';
import { PaymentNavigation } from '../../own-wallet/payment-navigation/payment-navigation';
import { WalletPagination } from '../../own-wallet/wallet-pagination/wallet-pagination';

@Component({
  selector: 'app-purchased-bundles',
  imports: [DatePipe, DecimalPipe, PaymentNavigation, RouterLink, WalletPagination],
  templateUrl: './purchased-bundles.html',
  styleUrl: './purchased-bundles.scss',
})
export class PurchasedBundles {
  protected readonly page = signal(1);
  protected readonly pageSize = 20;

  protected readonly purchases = httpResource<PageResult<PurchasedBundleDto>>(() => ({
    url: '/api/payment/bundles/purchased',
    params: { page: this.page(), pageSize: this.pageSize },
  }));

  protected readonly errorStatus = computed(() => {
    const failure = this.purchases.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
  protected readonly errorMessage = computed(() =>
    serverMessage(this.purchases.error(), 'Could not load your purchases. Try again in a moment.'),
  );
}
