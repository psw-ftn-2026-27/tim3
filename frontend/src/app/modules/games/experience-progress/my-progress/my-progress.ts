import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { ExperienceGainDto, ExperienceProgressDto } from '../../api/games-api-types';

const PAGE_SIZE = 10;

@Component({
  imports: [RouterLink],
  selector: 'app-my-progress',
  styleUrl: './my-progress.scss',
  templateUrl: './my-progress.html',
})
export class MyProgress {
  // The total XP, the current and next title and the title history. It is read once per visit.
  protected readonly progress = httpResource<ExperienceProgressDto>(
    () => '/api/games/experience/progress',
  );

  protected readonly progressErrorStatus = computed(() => {
    const failure = this.progress.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The XP the explorer has earned since reaching the current title, out of the XP between it and the next.
  protected readonly experienceIntoTitle = computed(() => {
    const progress = this.progress.value();
    return progress ? progress.totalExperience - progress.currentTitle.requiredExperience : 0;
  });

  protected readonly experienceBetweenTitles = computed(() => {
    const progress = this.progress.value();
    return progress?.nextTitle
      ? progress.nextTitle.requiredExperience - progress.currentTitle.requiredExperience
      : 0;
  });

  // Only the XP history is paged, so changing its page reloads only this resource.
  protected readonly page = signal(1);

  protected readonly history = httpResource<PageResult<ExperienceGainDto>>(
    () => `/api/games/experience/history?page=${this.page()}&pageSize=${PAGE_SIZE}`,
  );

  protected readonly historyErrorStatus = computed(() => {
    const failure = this.history.error();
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

  protected formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('en-GB');
  }

  protected formatTime(iso: string): string {
    return new Date(iso).toLocaleString('en-GB');
  }
}
