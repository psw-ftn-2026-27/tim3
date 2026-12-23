import { httpResource } from '@angular/common/http';
import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../shared/api/page-result';
import { Auth } from '../../auth/auth';
import { ExplorerStatus } from '../../header/explorer-status';
import {
  ActiveTourData,
  BlogData,
  CurrentChallengesData,
  OwnTourData,
  TourData,
} from '../../module-data';

// The home page of a logged-in user: what they can continue, and what is new in the modules.
@Component({
  imports: [RouterLink],
  selector: 'app-dashboard',
  styleUrl: './dashboard.scss',
  templateUrl: './dashboard.html',
})
export class Dashboard {
  private readonly auth = inject(Auth);
  protected readonly status = inject(ExplorerStatus);

  // The same name other users see: the email address up to the @.
  protected readonly name = computed(() => this.auth.user()?.email.split('@')[0] ?? '');
  protected readonly isAdministrator = computed(
    () => this.auth.user()?.roles.includes('administrator') ?? false,
  );

  // The server answers 404 when no tour is active, so an error here means nothing to continue.
  private readonly activeTourResource = httpResource<ActiveTourData>(() =>
    this.status.isExplorer() ? '/api/exploration/tour-executions/active' : undefined,
  );
  protected readonly activeTour = computed(() =>
    this.activeTourResource.hasValue() ? this.activeTourResource.value() : null,
  );

  // The drafts wait for their author. When they cannot be read, the section is left out.
  protected readonly ownTours = httpResource<OwnTourData[]>(() =>
    this.status.isExplorer() ? '/api/exploration/tours/mine' : undefined,
  );
  protected readonly drafts = computed(() =>
    this.ownTours.hasValue()
      ? this.ownTours
          .value()
          .filter((tour) => tour.status === 'Draft')
          .slice(0, 3)
      : [],
  );

  private readonly challengesResource = httpResource<CurrentChallengesData>(() =>
    this.status.isExplorer() ? '/api/games/thematic-challenges/solving/current' : undefined,
  );
  // This week's challenge, or this month's when the week has none.
  protected readonly challenge = computed(() => {
    if (!this.challengesResource.hasValue()) {
      return null;
    }
    const current = this.challengesResource.value();
    return current.weekly ?? current.monthly;
  });

  protected readonly tours = httpResource<PageResult<TourData>>(
    () => '/api/exploration/tours/published?page=1&pageSize=3',
  );
  protected readonly blogs = httpResource<PageResult<BlogData>>(
    () => '/api/social/blogs/published?page=1&pageSize=3',
  );

  protected date(value: string): string {
    return new Date(value).toLocaleDateString('en', { day: 'numeric', month: 'short' });
  }
}
