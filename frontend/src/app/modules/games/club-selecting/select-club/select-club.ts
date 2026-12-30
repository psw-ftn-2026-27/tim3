import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { ClubSelectionDto } from '../../api/games-api-types';
import { commandFailure } from '../../quiz-playing/quiz-playing';
import { ClubSelecting } from '../club-selecting';

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-select-club',
  styleUrl: './select-club.scss',
  templateUrl: './select-club.html',
})
export class SelectClub {
  private readonly clubSelecting = inject(ClubSelecting);

  // The current selection and the clubs the explorer can select now (none while the selection is locked).
  protected readonly selection = httpResource<ClubSelectionDto>(() => '/api/games/club-selection');

  protected readonly selectionErrorStatus = computed(() => {
    const failure = this.selection.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly form = form(signal({ clubId: '' }), (path) => {
    required(path.clubId);
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // An empty list also means that the lock has ended but there is no other club, so the date decides.
  protected isLocked(lockedUntil: string): boolean {
    return new Date(lockedUntil).getTime() > Date.now();
  }

  protected formatDate(iso: string): string {
    return new Date(iso).toLocaleDateString('en-GB');
  }

  // A refused selection can mean that the page is out of date, so the data is read again after a failure too.
  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.clubSelecting.selectClub({ clubId: this.form.clubId().value() });
    } catch (failure) {
      this.error.set(commandFailure(failure));
    } finally {
      // The chosen club may no longer be in the list that arrives, so nothing stays chosen.
      this.form.clubId().value.set('');
      this.selection.reload();
      this.pending.set(false);
    }
  }
}
