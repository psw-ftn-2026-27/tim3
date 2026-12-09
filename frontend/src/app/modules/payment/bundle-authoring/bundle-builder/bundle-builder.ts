import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  BundleDetailsDto,
  EligibleBundleTourDto,
  SaveBundleDto,
} from '../../api/payment-api-types';
import { BUNDLE_AUTHORING_URL, BundleAuthoring } from '../bundle-authoring';
import { BundleForm } from '../bundle-form/bundle-form';

@Component({
  selector: 'app-bundle-builder',
  imports: [BundleForm, RouterLink],
  templateUrl: './bundle-builder.html',
  styleUrl: './bundle-builder.scss',
})
export class BundleBuilder {
  private readonly authoring = inject(BundleAuthoring);
  private readonly router = inject(Router);

  readonly bundleId = input<string>();
  protected readonly pending = signal(false);
  protected readonly saveError = signal<string | null>(null);

  protected readonly details = httpResource<BundleDetailsDto>(() => {
    const id = this.bundleId();
    return id ? `${BUNDLE_AUTHORING_URL}/${id}` : undefined;
  });
  protected readonly tours = httpResource<EligibleBundleTourDto[]>(
    () => `${BUNDLE_AUTHORING_URL}/eligible-tours`,
  );
  protected readonly isReadOnly = computed(
    () => this.details.hasValue() && this.details.value().bundle.status !== 'Draft',
  );
  protected readonly loadError = computed(() => this.details.error() ?? this.tours.error());
  protected readonly errorStatus = computed(() => {
    const failure = this.loadError();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected retry(): void {
    if (this.details.error()) {
      this.details.reload();
    }
    if (this.tours.error()) {
      this.tours.reload();
    }
  }

  protected async save(bundle: SaveBundleDto): Promise<void> {
    if (this.pending()) {
      return;
    }

    this.pending.set(true);
    this.saveError.set(null);
    try {
      const id = this.bundleId();
      if (id) {
        await this.authoring.update(id, bundle);
      } else {
        await this.authoring.create(bundle);
      }
      await this.router.navigate(['/payment/bundles/manage'], {
        queryParams: { draftSaved: 'true' },
      });
    } catch (failure) {
      this.saveError.set(serverMessage(failure, 'Could not save the bundle draft.'));
    } finally {
      this.pending.set(false);
    }
  }
}
