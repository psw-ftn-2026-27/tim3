import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { PublishedTourDto, TourDto } from '../../api/exploration-api-types';
import { TourCard } from '../tour-card/tour-card';

@Component({
  imports: [FormField, RouterLink, TourCard],
  selector: 'app-tour-list',
  styleUrl: './tour-list.scss',
  templateUrl: './tour-list.html',
})
export class TourList {
  protected readonly auth = inject(Auth);

  // Only an explorer may author tours (the server answers 403 to anyone else), so only an
  // explorer is offered "Create tour" on an empty list.
  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  protected readonly tours = httpResource<PageResult<PublishedTourDto>>(
    () => '/api/exploration/tours/published?page=1&pageSize=20',
  );

  // A bought tour is opened instead of sold again. 100 is the largest page the server returns.
  private readonly purchased = httpResource<PageResult<TourDto>>(() =>
    this.isExplorer() ? '/api/exploration/tours/purchased?page=1&pageSize=100' : undefined,
  );
  private readonly purchasedIds = computed(
    () =>
      new Set(this.purchased.hasValue() ? this.purchased.value().items.map(({ id }) => id) : []),
  );

  // What the visitor can do with a tour from its card.
  protected action(tour: PublishedTourDto): 'none' | 'buy' | 'open' | 'own' {
    if (!this.isExplorer() || this.purchased.isLoading()) {
      return 'none';
    }
    if (tour.authorId === this.auth.user()?.id) {
      return 'own';
    }
    return this.purchasedIds().has(tour.id) ? 'open' : 'buy';
  }

  protected readonly toursErrorStatus = computed(() => {
    const failure = this.tours.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  private readonly model = signal({ name: '', difficulty: '' });

  protected readonly form = form(this.model);

  protected readonly hasFilters = computed(
    () => this.model().name !== '' || this.model().difficulty !== '',
  );

  protected readonly visibleTours = computed<PublishedTourDto[]>(() => {
    const all = this.tours.value()?.items ?? [];
    const name = this.model().name.toLowerCase();
    const difficulty = this.model().difficulty;
    return all.filter(
      (tour) =>
        tour.name.toLowerCase().includes(name) &&
        (difficulty === '' || tour.difficulty === difficulty),
    );
  });

  protected clearFilters(): void {
    this.form().reset({ name: '', difficulty: '' });
  }
}
