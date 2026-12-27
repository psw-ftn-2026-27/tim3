import { Component, input, output, signal } from '@angular/core';
import { FormField, form, validate } from '@angular/forms/signals';

// The highest whole number the server accepts.
const MAX_REVENUE = 2_147_483_647;

// What the list of tours is searched by. An empty name and null do not limit the search.
export interface TourFilters {
  name: string;
  minRevenueInEc: number | null;
  minCompletionPercent: number | null;
}

const NO_FILTERS: TourFilters = { name: '', minRevenueInEc: null, minCompletionPercent: null };

// The form for searching tours. The list changes only on Search, and only with valid values.
@Component({
  imports: [FormField],
  selector: 'app-tour-search',
  styleUrl: './tour-search.scss',
  templateUrl: './tour-search.html',
})
export class TourSearch {
  // Whether the list is limited now; only then is there something to clear.
  readonly filtered = input.required<boolean>();

  readonly searched = output<TourFilters>();

  protected readonly form = form(
    signal<TourFilters>(NO_FILTERS),
    (path) => {
      validate(path.minRevenueInEc, ({ value }) => {
        const revenue = value();
        return revenue === null ||
          (Number.isInteger(revenue) && revenue >= 0 && revenue <= MAX_REVENUE)
          ? null
          : {
              kind: 'revenue',
              message: `Enter a whole number from 0 to ${MAX_REVENUE.toLocaleString('en')}.`,
            };
      });
      validate(path.minCompletionPercent, ({ value }) => {
        const percent = value();
        return percent === null || (percent >= 0 && percent <= 100)
          ? null
          : { kind: 'percent', message: 'Enter a number from 0 to 100.' };
      });
    },
  );

  protected submit(event: Event): void {
    event.preventDefault();
    this.searched.emit({
      name: this.form.name().value().trim(),
      minRevenueInEc: this.form.minRevenueInEc().value(),
      minCompletionPercent: this.form.minCompletionPercent().value(),
    });
  }

  protected clearFilters(): void {
    this.form().reset(NO_FILTERS);
    this.searched.emit(NO_FILTERS);
  }
}
