import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  CompetitionChallengeDto,
  CompetitionDto,
  CreateCompetitionDto,
} from '../../api/games-api-types';
import { CompetitionAuthoring } from '../competition-authoring';
import { CompetitionForm } from '../competition-form/competition-form';

@Component({
  imports: [CompetitionForm, RouterLink],
  selector: 'app-edit-competition',
  styleUrl: './edit-competition.scss',
  templateUrl: './edit-competition.html',
})
export class EditCompetition {
  private readonly competitionAuthoring = inject(CompetitionAuthoring);

  readonly id = input.required<string>();

  protected readonly competition = httpResource<CompetitionDto>(
    () => `/api/games/competitions/${this.id()}`,
  );

  protected readonly competitionErrorStatus = computed(() => {
    const failure = this.competition.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);
  // A failed removal from the chain shows above the chain.
  protected readonly chainError = signal<string | null>(null);

  // The challenge whose row asks to confirm the deletion.
  protected readonly confirmingId = signal<string | null>(null);

  // Every type of challenge in the chain is edited on the existing edit page of its type.
  protected editPath(challenge: CompetitionChallengeDto): string[] {
    switch (challenge.type) {
      case 'Quiz':
        return ['/games/quizzes', challenge.id];
      case 'SocialChallenge':
        return ['/games/challenges', challenge.id, 'edit'];
      case 'LocationChallenge':
        return ['/games/location-challenges', challenge.id, 'edit'];
    }
  }

  protected typeLabel(challenge: CompetitionChallengeDto): string {
    switch (challenge.type) {
      case 'Quiz':
        return 'Quiz';
      case 'SocialChallenge':
        return 'Social challenge';
      case 'LocationChallenge':
        return 'Location challenge';
    }
  }

  // The form also reports the type, which is not sent, because it cannot be changed.
  protected async edit(dto: CreateCompetitionDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.competitionAuthoring.edit(this.id(), {
        name: dto.name,
        description: dto.description,
        experienceGained: dto.experienceGained,
        gatheringLatitude: dto.gatheringLatitude,
        gatheringLongitude: dto.gatheringLongitude,
        maxParticipants: dto.maxParticipants,
        maxTeamSize: dto.maxTeamSize,
        maxDurationInMinutes: dto.maxDurationInMinutes,
      });
      this.success.set('Competition saved.');
      this.competition.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not save the competition.'));
      focusElement('save-error');
    } finally {
      this.pending.set(false);
    }
  }

  // The question and the button replace each other, so the focus moves to the new one.
  protected askToDelete(challenge: CompetitionChallengeDto): void {
    this.chainError.set(null);
    this.confirmingId.set(challenge.id);
    focusElement('confirm-delete');
  }

  protected cancelDelete(challenge: CompetitionChallengeDto): void {
    this.confirmingId.set(null);
    focusElement('delete-' + challenge.id);
  }

  // Removing a challenge from the chain deletes it.
  protected async removeFromChain(challenge: CompetitionChallengeDto): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.competitionAuthoring.removeFromChain(challenge);
      this.competition.reload();
    } catch (failure) {
      this.confirmingId.set(null);
      this.chainError.set(serverMessage(failure, 'Could not delete the challenge.'));
      focusElement('chain-error');
    } finally {
      this.pending.set(false);
    }
  }

  // Every command starts by clearing the messages of the previous one.
  private clearMessages(): void {
    this.error.set(null);
    this.success.set(null);
    this.chainError.set(null);
  }
}
