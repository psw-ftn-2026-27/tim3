import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { CompetitionSummaryDto } from '../../api/games-api-types';

const PAGE_SIZE = 20;

@Component({
  imports: [RouterLink],
  selector: 'app-competition-list',
  styleUrl: './competition-list.scss',
  templateUrl: './competition-list.html',
})
export class CompetitionList {
  protected readonly page = signal(1);

  protected readonly competitions = httpResource<PageResult<CompetitionSummaryDto>>(
    () => `/api/games/competitions?page=${this.page()}&pageSize=${PAGE_SIZE}`,
  );

  protected readonly competitionsErrorStatus = computed(() => {
    const failure = this.competitions.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected hasNextPage(totalCount: number | undefined): boolean {
    return this.page() * PAGE_SIZE < (totalCount ?? 0);
  }

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }
}
