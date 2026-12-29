import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { focusElement } from '../../../../shared/util/focus-element';
import { NextTourDto, TourExecutionDto, TourSuggestionDto } from '../../api/exploration-api-types';
import { TourExecuting } from '../tour-executing';

@Component({
  imports: [RouterLink],
  selector: 'app-tour-execution',
  styleUrl: './tour-execution.scss',
  templateUrl: './tour-execution.html',
})
export class TourExecution {
  private readonly tourExecuting = inject(TourExecuting);

  readonly id = input.required<string>();

  // The server keeps the execution after the tour is over, so the page reads it by its id.
  protected readonly execution = httpResource<TourExecutionDto>(
    () => '/api/exploration/tour-executions/' + encodeURIComponent(this.id()),
  );
  protected readonly executionErrorStatus = computed(() => {
    const failure = this.execution.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // Only a completed tour gets a suggestion, so nothing is requested before the page knows that.
  protected readonly nextTour = httpResource<NextTourDto>(() =>
    this.execution.hasValue() && this.execution.value().status === 'Completed'
      ? '/api/exploration/tour-suggestions/after-execution/' + encodeURIComponent(this.id())
      : undefined,
  );

  protected readonly pending = signal(false);
  protected readonly dismissError = signal<string | null>(null);

  // The dismissed tour stays on the page until the next suggestion arrives. The clicked button is
  // disabled meanwhile, so the focus moves to the section's title.
  protected async dismiss(suggestion: TourSuggestionDto): Promise<void> {
    this.pending.set(true);
    this.dismissError.set(null);
    try {
      await this.tourExecuting.dismissSuggestion(suggestion.tourId);
      this.nextTour.reload();
      focusElement('next-tour-title');
    } catch {
      this.dismissError.set('Could not dismiss the suggestion.');
      focusElement('dismiss-error');
    } finally {
      this.pending.set(false);
    }
  }

  protected reasonText(suggestion: TourSuggestionDto): string {
    switch (suggestion.reason) {
      case 'CommonNext':
        return `${suggestion.userCount} explorers went on this tour next.`;
      case 'NewestBySameAuthor':
        return 'The newest tour by the same author.';
      case 'MostPopular':
        return 'The most popular tour right now.';
    }
  }

  protected formatTime(iso: string): string {
    return new Date(iso).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
  }
}
