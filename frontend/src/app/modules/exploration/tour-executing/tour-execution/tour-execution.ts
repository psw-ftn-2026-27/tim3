import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TourExecutionDto } from '../../api/exploration-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-tour-execution',
  styleUrl: './tour-execution.scss',
  templateUrl: './tour-execution.html',
})
export class TourExecution {
  readonly id = input.required<string>();

  // The server keeps the execution after the tour is over, so the page reads it by its id.
  protected readonly execution = httpResource<TourExecutionDto>(
    () => '/api/exploration/tour-executions/' + encodeURIComponent(this.id()),
  );
  protected readonly executionErrorStatus = computed(() => {
    const failure = this.execution.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected formatTime(iso: string): string {
    return new Date(iso).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
  }
}
