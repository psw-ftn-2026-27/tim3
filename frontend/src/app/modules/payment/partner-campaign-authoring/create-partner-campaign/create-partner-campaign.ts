import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, max, min, required, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { PartnerCampaignProductDto } from '../../api/payment-api-types';
import { PARTNER_CAMPAIGNS_URL, PartnerCampaignAuthoring } from '../partner-campaign-authoring';

@Component({
  selector: 'app-create-partner-campaign',
  imports: [DecimalPipe, FormField, RouterLink],
  templateUrl: './create-partner-campaign.html',
  styleUrl: './create-partner-campaign.scss',
})
export class CreatePartnerCampaign {
  private readonly authoring = inject(PartnerCampaignAuthoring);
  private readonly router = inject(Router);

  private readonly model = signal({
    name: '',
    startsOn: '',
    endsOn: '',
    commissionPercent: null as number | null,
  });

  protected readonly campaignForm = form(this.model, (path) => {
    validate(path.name, ({ value }) =>
      value().trim() ? null : { kind: 'blank', message: 'Enter a campaign name.' },
    );
    required(path.startsOn, { message: 'Choose a start date.' });
    required(path.endsOn, { message: 'Choose an end date.' });
    validate(path.endsOn, ({ value, valueOf }) => {
      const endsOn = value();
      const startsOn = valueOf(path.startsOn);
      return !startsOn || !endsOn || endsOn >= startsOn
        ? null
        : { kind: 'dateRange', message: 'The end date must be on or after the start date.' };
    });
    required(path.commissionPercent, { message: 'Enter the commission percentage.' });
    min(path.commissionPercent, 1, { message: 'Enter at least 1%.' });
    max(path.commissionPercent, 30, { message: 'Enter no more than 30%.' });
    validate(path.commissionPercent, ({ value }) => {
      const percent = value();
      return percent === null || Number.isInteger(percent)
        ? null
        : { kind: 'integer', message: 'Enter a whole percentage.' };
    });
  });

  protected readonly products = httpResource<PartnerCampaignProductDto[]>(
    () => `${PARTNER_CAMPAIGNS_URL}/available-products`,
  );
  protected readonly errorStatus = computed(() => {
    const failure = this.products.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
  protected readonly selectedIds = signal<string[]>([]);
  protected readonly pending = signal(false);
  protected readonly saveError = signal<string | null>(null);
  protected readonly canSave = computed(
    () => !this.pending() && this.selectedIds().length > 0 && this.campaignForm().valid(),
  );

  protected toggleTour(productId: string): void {
    this.selectedIds.update((selected) =>
      selected.includes(productId)
        ? selected.filter((id) => id !== productId)
        : [...selected, productId],
    );
  }

  protected async create(event: Event): Promise<void> {
    event.preventDefault();
    const { name, startsOn, endsOn, commissionPercent } = this.model();
    if (!this.canSave() || commissionPercent === null) {
      return;
    }

    this.pending.set(true);
    this.saveError.set(null);
    try {
      await this.authoring.create({
        name: name.trim(),
        startsOn,
        endsOn,
        commissionPercent,
        productIds: this.selectedIds(),
      });
      await this.router.navigate(['/payment/partner-campaigns']);
    } catch (failure) {
      this.saveError.set(serverMessage(failure, 'Could not create the campaign.'));
    } finally {
      this.pending.set(false);
    }
  }
}
