import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { FormField, form, required, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import {
  ChallengesDto,
  ClubsDto,
  FunnelDto,
  SalesDto,
  TourActivityDto,
} from '../../shared/api/administration';
import { Funnel } from './funnel/funnel';
import { Indicator, IndicatorCard } from './indicator-card/indicator-card';
import { IndicatorChart } from './indicator-chart/indicator-chart';

const BASE_URL = '/api/administration/analytics';

// The administrator's business figures for a period, a chart of the selected one, and the funnel
// from the purchase of a tour to its completion.
@Component({
  imports: [FormField, Funnel, IndicatorCard, IndicatorChart, RouterLink],
  selector: 'app-analytics-dashboard',
  styleUrl: './analytics-dashboard.scss',
  templateUrl: './analytics-dashboard.html',
})
export class AnalyticsDashboard {
  // The period of the figures on the page. Choosing Custom does not change it until Show.
  protected readonly period = signal(lastDays(30));

  protected readonly periodForm = form(signal({ choice: '30', from: '', to: '' }), (path) => {
    required(path.from, { message: 'Enter the start date.' });
    required(path.to, { message: 'Enter the end date.' });
    validate(path.to, ({ value, valueOf }) => {
      const from = valueOf(path.from);
      const to = value();
      return from === '' || to === '' || from <= to
        ? null
        : { kind: 'range', message: 'The end date must not be before the start date.' };
    });
    validate(path.to, ({ value }) =>
      value() <= todayUtc()
        ? null
        : { kind: 'future', message: 'The end date must not be in the future.' },
    );
  });

  // One request for each module that gives the figures, so when one fails the others still show.
  private readonly sales = httpResource<SalesDto>(() => this.url('sales'));
  private readonly tourActivity = httpResource<TourActivityDto>(() => this.url('tour-activity'));
  private readonly challenges = httpResource<ChallengesDto>(() => this.url('challenges'));
  private readonly clubs = httpResource<ClubsDto>(() => this.url('clubs'));

  // The funnel joins the data of two modules, so it has a request of its own.
  protected readonly funnel = httpResource<FunnelDto>(() => this.url('funnel'));

  // All five requests need the same role, so the first one tells whether the user may see the page.
  protected readonly accessErrorStatus = computed(() => {
    const failure = this.sales.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // Reading value() of a failed resource throws, so hasValue() is checked first.
  protected readonly indicators = computed<Indicator[]>(() => {
    const sales = this.sales.hasValue() ? this.sales.value() : null;
    const tours = this.tourActivity.hasValue() ? this.tourActivity.value() : null;
    const challenges = this.challenges.hasValue() ? this.challenges.value() : null;
    const clubs = this.clubs.hasValue() ? this.clubs.value() : null;

    const salesLoading = this.sales.isLoading();
    const toursLoading = this.tourActivity.isLoading();
    const challengesLoading = this.challenges.isLoading();
    const clubsLoading = this.clubs.isLoading();

    return [
      {
        label: 'Revenue',
        unit: ' EC',
        metric: sales?.revenueInEc ?? null,
        loading: salesLoading,
      },
      { label: 'Sold tours', unit: '', metric: sales?.soldTours ?? null, loading: salesLoading },
      {
        label: 'Started tours',
        unit: '',
        metric: tours?.startedTours ?? null,
        loading: toursLoading,
      },
      {
        label: 'Completed tours',
        unit: '',
        metric: tours?.completedTours ?? null,
        loading: toursLoading,
      },
      {
        label: 'Solved challenges',
        unit: '',
        metric: challenges?.solvedChallenges ?? null,
        loading: challengesLoading,
      },
      {
        label: 'Active clubs',
        unit: '',
        metric: clubs?.activeClubs ?? null,
        loading: clubsLoading,
      },
    ];
  });

  // The position of the selected card; it stays the same when the period changes.
  protected readonly selectedIndex = signal(0);
  protected readonly selected = computed(() => this.indicators()[this.selectedIndex()]);

  protected showLastDays(days: number): void {
    this.period.set(lastDays(days));
  }

  protected showCustomPeriod(event: Event): void {
    event.preventDefault();
    this.period.set({
      from: this.periodForm.from().value(),
      to: this.periodForm.to().value(),
    });
  }

  protected retry(): void {
    for (const resource of [
      this.sales,
      this.tourActivity,
      this.challenges,
      this.clubs,
      this.funnel,
    ]) {
      if (resource.error()) {
        resource.reload();
      }
    }
  }

  protected formatDate(date: string): string {
    return new Date(date).toLocaleDateString('en', {
      day: 'numeric',
      month: 'short',
      year: 'numeric',
      timeZone: 'UTC',
    });
  }

  private url(endpoint: string): string {
    return `${BASE_URL}/${endpoint}?from=${this.period().from}&to=${this.period().to}`;
  }
}

// The server compares with today's UTC date, so the page does the same.
function todayUtc(): string {
  return new Date().toISOString().slice(0, 10);
}

// Today and the days before it; both dates are included.
function lastDays(days: number): { from: string; to: string } {
  const start = new Date();
  start.setUTCDate(start.getUTCDate() - (days - 1));
  return { from: start.toISOString().slice(0, 10), to: todayUtc() };
}
