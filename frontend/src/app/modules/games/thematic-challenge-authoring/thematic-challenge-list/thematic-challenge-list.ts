import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Analytics } from '../../../../shared/analytics/analytics';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  CurrentThematicChallengesDto,
  ThematicChallengeFilterDto,
  ThematicChallengeKind,
  ThematicChallengeSummaryDto,
} from '../../api/games-api-types';
import { CurrentThematicChallengeCard } from '../current-thematic-challenge-card/current-thematic-challenge-card';
import { ThematicChallengeAuthoring } from '../thematic-challenge-authoring';

const PAGE_SIZE = 20;

@Component({
  imports: [CurrentThematicChallengeCard, FormField, RouterLink],
  selector: 'app-thematic-challenge-list',
  styleUrl: './thematic-challenge-list.scss',
  templateUrl: './thematic-challenge-list.html',
})
export class ThematicChallengeList {
  private readonly thematicChallengeAuthoring = inject(ThematicChallengeAuthoring);
  private readonly analytics = inject(Analytics);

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

  // The current weekly and monthly thematic challenges shown above the list.
  protected readonly current = httpResource<CurrentThematicChallengesDto>(
    () => '/api/games/thematic-challenges/current',
  );

  protected readonly hasFilters = computed(() => this.model().kind !== '');

  protected readonly pending = signal(false);
  // A failed deletion or publication shows above the list.
  protected readonly error = signal<string | null>(null);
  // A successful publication shows above the list; the next command clears it.
  protected readonly success = signal<string | null>(null);
  // Deleting removes the whole chain and cannot be undone, so the row first asks for confirmation.
  protected readonly confirmingDeleteId = signal<string | null>(null);
  // Publishing also publishes the whole chain, so the row first asks for confirmation.
  protected readonly confirmingPublishId = signal<string | null>(null);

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

  // Only the date: the time of day of a publication or deadline is not useful in the list.
  protected date(iso: string | null): string {
    return iso === null ? '' : new Date(iso).toLocaleDateString('sr-RS');
  }

  protected askToDelete(id: string): void {
    this.error.set(null);
    this.success.set(null);
    this.confirmingPublishId.set(null);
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
    this.success.set(null);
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

  protected askToPublish(id: string): void {
    this.error.set(null);
    this.success.set(null);
    this.confirmingDeleteId.set(null);
    this.confirmingPublishId.set(id);
  }

  protected cancelPublish(): void {
    this.confirmingPublishId.set(null);
  }

  protected async confirmPublish(): Promise<void> {
    const id = this.confirmingPublishId();
    if (id === null) {
      return;
    }
    this.pending.set(true);
    this.error.set(null);
    this.success.set(null);
    try {
      await this.thematicChallengeAuthoring.publish(id);
      // Publishing also publishes the chain, but it is one action, so it records one event.
      this.analytics.record('challenge_published', {
        challenge_id: id,
        publication: 'first',
        challenge_type: 'thematic',
      });
      this.success.set('Thematic challenge published together with its chain.');
      this.challenges.reload();
      this.current.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not publish the thematic challenge.'));
    } finally {
      this.confirmingPublishId.set(null);
      this.pending.set(false);
    }
  }
}
