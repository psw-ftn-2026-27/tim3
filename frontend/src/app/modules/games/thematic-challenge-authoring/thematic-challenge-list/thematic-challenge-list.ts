import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  ThematicChallengeFilterDto,
  ThematicChallengeKind,
  ThematicChallengeSummaryDto,
} from '../../api/games-api-types';
import { ThematicChallengeAuthoring } from '../thematic-challenge-authoring';

const PAGE_SIZE = 20;

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-thematic-challenge-list',
  styleUrl: './thematic-challenge-list.scss',
  templateUrl: './thematic-challenge-list.html',
})
export class ThematicChallengeList {
  private readonly thematicChallengeAuthoring = inject(ThematicChallengeAuthoring);

  protected readonly page = signal(1);

  // An empty kind shows weekly and monthly thematic challenges together.
  private readonly model = signal({ kind: '' as '' | ThematicChallengeKind });

  protected readonly filterForm = form(this.model);

  private readonly filter = computed<ThematicChallengeFilterDto>(() => {
    const kind = this.model().kind;
    return { kind: kind === '' ? null : kind };
  });

  protected readonly challenges = httpResource<PageResult<ThematicChallengeSummaryDto>>(() => {
    const kind = this.filter().kind;
    const kindQuery = kind === null ? '' : `&kind=${kind}`;
    return `/api/games/thematic-challenges?page=${this.page()}&pageSize=${PAGE_SIZE}${kindQuery}`;
  });

  protected readonly challengesErrorStatus = computed(() => {
    const failure = this.challenges.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly hasFilters = computed(() => this.model().kind !== '');

  protected readonly pending = signal(false);
  // A failed deletion shows above the list.
  protected readonly error = signal<string | null>(null);
  // Deleting removes the whole chain and cannot be undone, so the row first asks for confirmation.
  protected readonly confirmingDeleteId = signal<string | null>(null);

  protected hasNextPage(totalCount: number | undefined): boolean {
    return this.page() * PAGE_SIZE < (totalCount ?? 0);
  }

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }

  // A different kind has its own pages, so the list starts again from the first one.
  protected changeKind(): void {
    this.page.set(1);
  }

  protected clearFilters(): void {
    this.filterForm().reset({ kind: '' });
    this.page.set(1);
  }

  protected askToDelete(id: string): void {
    this.error.set(null);
    this.confirmingDeleteId.set(id);
  }

  protected cancelDelete(): void {
    this.confirmingDeleteId.set(null);
  }

  protected async confirmDelete(): Promise<void> {
    const id = this.confirmingDeleteId();
    if (id === null) {
      return;
    }
    this.confirmingDeleteId.set(null);
    this.pending.set(true);
    this.error.set(null);
    // Deleting the only thematic challenge on a later page would leave that page empty,
    // so the list then moves back one page instead of reloading the same one.
    const lastOnPage = this.page() > 1 && this.challenges.value()?.items.length === 1;
    try {
      await this.thematicChallengeAuthoring.delete(id);
      if (lastOnPage) {
        this.previousPage();
      } else {
        this.challenges.reload();
      }
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not delete the thematic challenge.'));
    } finally {
      this.pending.set(false);
    }
  }
}
