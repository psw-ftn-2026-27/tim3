import { Component, computed, input, output } from '@angular/core';

// "Previous" and "Next" under a list of the profile. A list that fits on one page shows neither.
@Component({
  selector: 'app-list-paging',
  styleUrl: './list-paging.scss',
  templateUrl: './list-paging.html',
})
export class ListPaging {
  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly totalCount = input.required<number>();
  readonly pending = input(false);

  readonly pageChange = output<number>();

  protected readonly lastPage = computed(() =>
    Math.max(1, Math.ceil(this.totalCount() / this.pageSize())),
  );
}
