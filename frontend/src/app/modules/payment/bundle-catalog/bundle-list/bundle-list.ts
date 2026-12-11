import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import {
  LocationMap,
  MapCircle,
  MapLocation,
} from '../../../../shared/map/location-map/location-map';
import { serverMessage } from '../../../../shared/util/server-message';
import { BundleSummaryDto } from '../../api/payment-api-types';
import { PaymentNavigation } from '../../own-wallet/payment-navigation/payment-navigation';
import { WalletPagination } from '../../own-wallet/wallet-pagination/wallet-pagination';
import { BundleCatalogCard } from '../bundle-catalog-card/bundle-catalog-card';

@Component({
  selector: 'app-bundle-list',
  imports: [
    BundleCatalogCard,
    FormField,
    LocationMap,
    PaymentNavigation,
    RouterLink,
    WalletPagination,
  ],
  templateUrl: './bundle-list.html',
  styleUrl: './bundle-list.scss',
})
export class BundleList {
  private readonly filterModel = signal({ name: '', priceOrder: 'ascending' });
  protected readonly filters = form(this.filterModel);
  protected readonly name = computed(() => this.filterModel().name.trim());
  protected readonly page = signal(1);
  protected readonly pageSize = 20;

  protected readonly appliedLocation = signal<MapCircle | null>(null);

  protected readonly bundles = httpResource<PageResult<BundleSummaryDto>>(() => {
    const area = this.appliedLocation();
    return {
      url: '/api/payment/bundles',
      params: {
        name: this.name(),
        descending: this.filterModel().priceOrder === 'descending',
        page: this.page(),
        pageSize: this.pageSize,
        ...(area && {
          latitude: area.center.latitude,
          longitude: area.center.longitude,
          radiusInMetres: area.radiusInMetres,
        }),
      },
    };
  });

  protected readonly errorStatus = computed(() => {
    const failure = this.bundles.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
  protected readonly errorMessage = computed(() =>
    serverMessage(this.bundles.error(), 'Could not load bundles. Try again in a moment.'),
  );

  protected readonly showLocation = signal(false);
  protected readonly location = form(signal({ radiusInMetres: 5000 as number | null }));
  protected readonly centre = signal<MapLocation | null>(null);
  protected readonly circle = computed<MapCircle | null>(() => {
    const centre = this.centre();
    const radiusInMetres = this.location.radiusInMetres().value();
    return centre &&
      radiusInMetres !== null &&
      Number.isFinite(radiusInMetres) &&
      radiusInMetres > 0
      ? { center: centre, radiusInMetres }
      : null;
  });

  protected applyLocation(): void {
    const area = this.circle();
    if (!area) return;
    this.page.set(1);
    this.appliedLocation.set(area);
    this.showLocation.set(false);
  }

  protected clearFilters(): void {
    this.appliedLocation.set(null);
    this.filters().reset({ name: '', priceOrder: 'ascending' });
    this.location().reset({ radiusInMetres: 5000 });
    this.centre.set(null);
    this.showLocation.set(false);
    this.page.set(1);
  }
}
