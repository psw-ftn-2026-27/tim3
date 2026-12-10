import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { TrialOfferDto } from '../../api/payment-api-types';
import { TourTrial, TRIALS_URL } from '../tour-trial';

@Component({
  selector: 'app-trial-page',
  imports: [RouterLink],
  templateUrl: './trial-page.html',
  styleUrl: './trial-page.scss',
})
export class TrialPage {
  private readonly tourTrial = inject(TourTrial);
  private readonly router = inject(Router);

  // The tour page links here with ?tourId=…, the same way it links to the cart.
  readonly tourId = input<string>();

  protected readonly offer = httpResource<TrialOfferDto>(() => {
    const tourId = this.tourId();
    return tourId ? `${TRIALS_URL}/${encodeURIComponent(tourId)}/offer` : undefined;
  });
  protected readonly offerErrorStatus = computed(() => {
    const failure = this.offer.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly startPending = signal(false);
  protected readonly startError = signal<string | null>(null);

  // Whether the buyer may start the trial is decided by the server, so a refusal arrives as its
  // message and the buyer stays on this page.
  protected async start(tourId: string): Promise<void> {
    this.startPending.set(true);
    this.startError.set(null);
    try {
      await this.tourTrial.start(tourId);
      await this.router.navigate(['/exploration/tours', tourId]);
    } catch (failure) {
      this.startError.set(serverMessage(failure, 'Proba nije mogla da se započne.'));
    } finally {
      this.startPending.set(false);
    }
  }
}
