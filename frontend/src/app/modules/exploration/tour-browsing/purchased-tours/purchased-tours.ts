import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { ActiveTourDto, TourDto } from '../../api/exploration-api-types';
import { TourCard } from '../tour-card/tour-card';

@Component({
  imports: [RouterLink, TourCard],
  selector: 'app-purchased-tours',
  styleUrl: './purchased-tours.scss',
  templateUrl: './purchased-tours.html',
})
export class PurchasedTours {
  private readonly pageSize = 20;
  protected readonly page = signal(1);
  protected readonly tours = httpResource<PageResult<TourDto>>(
    () => `/api/exploration/tours/purchased?page=${this.page()}&pageSize=${this.pageSize}`,
  );
  // 404 means that no tour is in progress.
  protected readonly activeTour = httpResource<ActiveTourDto>(
    () => '/api/exploration/tour-executions/active',
  );
  protected readonly lastPage = computed(() =>
    Math.ceil((this.tours.value()?.totalCount ?? 0) / this.pageSize),
  );
  protected readonly toursErrorStatus = computed(() => {
    const failure = this.tours.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });
}
