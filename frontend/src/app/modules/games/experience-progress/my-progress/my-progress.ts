import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { TabTransition } from '../../../../shared/util/tab-transition';
import {
  CreateGoalDto,
  EditGoalDto,
  ExperienceGainDto,
  ExperienceProgressDto,
  PersonalGoalDto,
  PersonalGoalsDto,
} from '../../api/games-api-types';
import { ExperienceProgress } from '../experience-progress';
import { GoalCard, GoalCardMode } from '../goal-card/goal-card';
import { GoalForm } from '../goal-form/goal-form';

const PAGE_SIZE = 10;

// An explorer holds at most this many active goals; the server enforces it, the page only explains it.
const MAX_ACTIVE_GOALS = 5;

@Component({
  imports: [GoalCard, GoalForm, RouterLink],
  selector: 'app-my-progress',
  styleUrl: './my-progress.scss',
  templateUrl: './my-progress.html',
})
export class MyProgress {
  private readonly experienceProgress = inject(ExperienceProgress);
  private readonly tabTransition = inject(TabTransition);

  // The tab the explorer is looking at; it starts on XP and titles on every visit.
  protected readonly tab = signal<'experience' | 'goals'>('experience');

  // The open tab's pill slides to the chosen tab (shared/util/tab-transition.ts).
  protected open(tab: 'experience' | 'goals'): void {
    this.tabTransition.run(() => this.tab.set(tab));
  }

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

  // The active goals, the history of fulfilled and expired goals and the statistics, read once per visit.
  protected readonly goals = httpResource<PersonalGoalsDto>(() => '/api/games/personal-goals');

  protected readonly goalsErrorStatus = computed(() => {
    const failure = this.goals.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly goalLimitReached = computed(
    () => (this.goals.value()?.active.length ?? 0) >= MAX_ACTIVE_GOALS,
  );

  // The inline New Goal section is open; closing it discards the form, so it opens empty next time.
  protected readonly formOpen = signal(false);
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected openForm(): void {
    this.error.set(null);
    this.formOpen.set(true);
  }

  protected closeForm(): void {
    this.formOpen.set(false);
  }

  protected async createGoal(dto: CreateGoalDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.experienceProgress.createGoal(dto);
      this.formOpen.set(false);
      this.goals.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the goal.'));
    } finally {
      this.pending.set(false);
    }
  }

  // At most one active goal card is open, either in its edit form or in its delete confirmation.
  protected readonly openedGoal = signal<{ goalId: string; mode: GoalCardMode } | null>(null);
  protected readonly goalPending = signal(false);
  // The message of a failed edit or delete, shown only in the card of that goal.
  protected readonly goalError = signal<{ goalId: string; message: string } | null>(null);

  protected cardMode(goalId: string): GoalCardMode {
    const opened = this.openedGoal();
    return opened?.goalId === goalId ? opened.mode : 'view';
  }

  protected cardError(goalId: string): string | null {
    const error = this.goalError();
    return error?.goalId === goalId ? error.message : null;
  }

  protected openGoal(goalId: string, mode: GoalCardMode): void {
    this.goalError.set(null);
    this.openedGoal.set({ goalId, mode });
  }

  protected closeGoal(): void {
    this.goalError.set(null);
    this.openedGoal.set(null);
  }

  protected async editGoal(goalId: string, dto: EditGoalDto): Promise<void> {
    this.goalPending.set(true);
    this.goalError.set(null);
    try {
      await this.experienceProgress.editGoal(goalId, dto);
      this.openedGoal.set(null);
      this.goals.reload();
    } catch (failure) {
      this.goalError.set({ goalId, message: serverMessage(failure, 'Could not save the goal.') });
    } finally {
      this.goalPending.set(false);
    }
  }

  protected async deleteGoal(goalId: string): Promise<void> {
    this.goalPending.set(true);
    this.goalError.set(null);
    try {
      await this.experienceProgress.deleteGoal(goalId);
      this.openedGoal.set(null);
      this.goals.reload();
    } catch (failure) {
      this.goalError.set({ goalId, message: serverMessage(failure, 'Could not delete the goal.') });
    } finally {
      this.goalPending.set(false);
    }
  }

  // The gain that fulfils a goal may pass its target (350 XP towards 200); the history shows at most the target.
  protected shownProgress(goal: PersonalGoalDto): number {
    return Math.min(goal.progress, goal.targetValue);
  }

  // A statistic the server could not compute yet (no finished or no fulfilled goals) is shown as N/A.
  protected formatPercentage(percentage: number | null): string {
    return percentage === null ? 'N/A' : `${percentage.toFixed(0)}%`;
  }

  protected formatHours(hours: number | null): string {
    return hours === null ? 'N/A' : `${hours.toFixed(1)} h`;
  }
}
