import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SaveBundleDto } from '../api/payment-api-types';

export const BUNDLE_AUTHORING_URL = '/api/payment/bundles/manage';

@Injectable({ providedIn: 'root' })
export class BundleAuthoring {
  private readonly http = inject(HttpClient);

  async create(bundle: SaveBundleDto): Promise<void> {
    await firstValueFrom(this.http.post<string>(BUNDLE_AUTHORING_URL, bundle));
  }

  async update(bundleId: string, bundle: SaveBundleDto): Promise<void> {
    await firstValueFrom(this.http.put<void>(`${BUNDLE_AUTHORING_URL}/${bundleId}`, bundle));
  }

  async publish(bundleId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BUNDLE_AUTHORING_URL}/${bundleId}/publish`, {}));
  }

  async archive(bundleId: string): Promise<void> {
    await firstValueFrom(this.http.post<void>(`${BUNDLE_AUTHORING_URL}/${bundleId}/archive`, {}));
  }

  async delete(bundleId: string): Promise<void> {
    await firstValueFrom(this.http.delete<void>(`${BUNDLE_AUTHORING_URL}/${bundleId}`));
  }
}
