import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TourPerformanceDto, TourSortColumn } from '../../../shared/api/administration';

// One page of tours. The server sorts them; the table only reports which column was clicked.
@Component({
  imports: [RouterLink],
  selector: 'app-tour-table',
  styleUrl: './tour-table.scss',
  templateUrl: './tour-table.html',
})
export class TourTable {
  readonly tours = input.required<TourPerformanceDto[]>();
  readonly sortBy = input.required<TourSortColumn>();
  readonly descending = input.required<boolean>();

  readonly sortChosen = output<TourSortColumn>();

  protected readonly columns: { sortBy: TourSortColumn; label: string }[] = [
    { sortBy: 'Revenue', label: 'Revenue' },
    { sortBy: 'SoldTours', label: 'Sold tours' },
    { sortBy: 'CompletionPercent', label: 'Completion' },
  ];

  // Only the column the tours are sorted by has a direction.
  protected direction(column: TourSortColumn): 'ascending' | 'descending' | null {
    if (column !== this.sortBy()) {
      return null;
    }
    return this.descending() ? 'descending' : 'ascending';
  }

  protected formatNumber(value: number): string {
    return value.toLocaleString('en');
  }

  // Null means that nobody started the tour in the period, which is not the same as 0%.
  protected percentText(percent: number | null): string {
    return percent === null
      ? '–'
      : `${percent.toLocaleString('en', { maximumFractionDigits: 1 })}%`;
  }
}
