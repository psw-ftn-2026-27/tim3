import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { TourDto, TourStatus } from '../../api/exploration-api-types';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-my-tours',
  styleUrl: './my-tours.scss',
  templateUrl: './my-tours.html',
})
export class MyTours {
  protected readonly tours = httpResource<TourDto[]>(() => '/api/exploration/tours/mine');

  protected readonly toursErrorStatus = computed(() => {
    const failure = this.tours.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly filterForm = form(signal({ status: '' as '' | TourStatus }));

  protected readonly visibleTours = computed(() => {
    const status = this.filterForm.status().value();
    const tours = this.tours.hasValue() ? this.tours.value() : [];
    return status === '' ? tours : tours.filter((tour) => tour.status === status);
  });

  // A draft opens in the editor; a published or archived tour opens on the page where its author
  // manages it.
  protected tourLink(tour: TourDto): string[] {
    return ['/exploration/mine', tour.id, tour.status === 'Draft' ? 'edit' : 'key-points'];
  }

  protected date(iso: string): string {
    return new Date(iso).toLocaleDateString('en-GB');
  }
}
