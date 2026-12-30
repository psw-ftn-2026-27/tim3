import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ConquestOverviewDto } from '../../api/games-api-types';
import { ConquestChallengeList } from '../conquest-challenge-list/conquest-challenge-list';

@Component({
  imports: [ConquestChallengeList, RouterLink],
  selector: 'app-conquest-overview',
  styleUrl: './conquest-overview.scss',
  templateUrl: './conquest-overview.html',
})
export class ConquestOverview {
  protected readonly overview = httpResource<ConquestOverviewDto>(() => '/api/games/conquest');

  protected readonly overviewErrorStatus = computed(() => {
    const failure = this.overview.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The id of the neighbourhood whose challenges are shown; null while none is open.
  protected readonly openNeighbourhood = signal<string | null>(null);

  protected toggle(neighbourhoodId: string): void {
    this.openNeighbourhood.update((open) => (open === neighbourhoodId ? null : neighbourhoodId));
  }
}
