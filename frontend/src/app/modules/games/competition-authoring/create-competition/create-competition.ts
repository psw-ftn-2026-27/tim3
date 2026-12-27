import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { CreateCompetitionDto } from '../../api/games-api-types';
import { CompetitionAuthoring } from '../competition-authoring';
import { CompetitionForm } from '../competition-form/competition-form';

@Component({
  imports: [CompetitionForm, RouterLink],
  selector: 'app-create-competition',
  styleUrl: './create-competition.scss',
  templateUrl: './create-competition.html',
})
export class CreateCompetition {
  private readonly competitionAuthoring = inject(CompetitionAuthoring);
  private readonly router = inject(Router);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async create(dto: CreateCompetitionDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      const id = await this.competitionAuthoring.create(dto);
      // The next step is adding challenges to the chain, which is done on the edit page.
      await this.router.navigate(['/games/competitions', id, 'edit']);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not create the competition.'));
      focusElement('save-error');
    } finally {
      this.pending.set(false);
    }
  }
}
