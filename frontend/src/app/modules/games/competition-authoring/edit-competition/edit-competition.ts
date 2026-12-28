import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  CompetitionChallengeDto,
  CompetitionDto,
  CreateCompetitionDto,
} from '../../api/games-api-types';
import { CompetitionAuthoring } from '../competition-authoring';
import { CompetitionForm } from '../competition-form/competition-form';

// One pin on the map of the chain.
interface ChainPlace {
  name: string;
  location: MapLocation;
}

// The actions that cannot be taken back, so the page asks to confirm them first.
type ConfirmedAction = 'publish' | 'archive' | 'delete';

@Component({
  imports: [CompetitionForm, LocationMap, RouterLink],
  selector: 'app-edit-competition',
  styleUrl: './edit-competition.scss',
  templateUrl: './edit-competition.html',
})
export class EditCompetition {
  private readonly competitionAuthoring = inject(CompetitionAuthoring);
  private readonly router = inject(Router);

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

  // The outcome of an action on the competition's status shows next to the buttons for it.
  protected readonly statusError = signal<string | null>(null);
  protected readonly statusSuccess = signal<string | null>(null);

  // The action whose question replaces the buttons in the status section.
  protected readonly confirmingAction = signal<ConfirmedAction | null>(null);

  // While the competition reloads, the page still shows the buttons of its old status.
  protected readonly actionsDisabled = computed(
    () => this.pending() || this.competition.isLoading(),
  );

  // The challenge whose row asks to confirm the deletion.
  protected readonly confirmingId = signal<string | null>(null);

  // What the map of the chain shows: the saved gathering place first, then every challenge that has a location.
  private readonly places = computed<ChainPlace[]>(() => {
    if (!this.competition.hasValue()) {
      return [];
    }
    const competition = this.competition.value();
    const places: ChainPlace[] = [
      {
        name: 'Gathering location',
        location: {
          latitude: competition.gatheringLatitude,
          longitude: competition.gatheringLongitude,
        },
      },
    ];
    for (const { name, latitude, longitude } of competition.chain) {
      if (latitude !== null && longitude !== null) {
        places.push({ name, location: { latitude, longitude } });
      }
    }
    return places;
  });
  protected readonly placeLocations = computed(() => this.places().map((place) => place.location));

  // The name of the pin the administrator clicked on; null until one is clicked.
  protected readonly pickedPlace = signal<string | null>(null);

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

  protected pickPlace(index: number): void {
    this.pickedPlace.set(this.places()[index].name);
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
      this.reloadCompetition();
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
    this.confirmingAction.set(null);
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
      this.reloadCompetition();
    } catch (failure) {
      this.confirmingId.set(null);
      this.chainError.set(serverMessage(failure, 'Could not delete the challenge.'));
      focusElement('chain-error');
    } finally {
      this.pending.set(false);
    }
  }

  // The page asks one question at a time, so this one closes the question in the chain.
  protected askToConfirm(action: ConfirmedAction): void {
    this.clearMessages();
    this.confirmingId.set(null);
    this.confirmingAction.set(action);
    focusElement('confirm-action');
  }

  protected cancelAction(action: ConfirmedAction): void {
    this.confirmingAction.set(null);
    focusElement('ask-' + action);
  }

  protected async confirmAction(action: ConfirmedAction): Promise<void> {
    switch (action) {
      case 'publish':
        return this.publish();
      case 'archive':
        return this.archive();
      case 'delete':
        return this.remove();
    }
  }

  protected async retire(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.competitionAuthoring.retire(this.id());
      this.showNewStatus('Competition retired.');
    } catch (failure) {
      this.showStatusError(serverMessage(failure, 'Could not retire the competition.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async reactivate(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.competitionAuthoring.reactivate(this.id());
      this.showNewStatus('Competition reactivated.');
    } catch (failure) {
      this.showStatusError(serverMessage(failure, 'Could not reactivate the competition.'));
    } finally {
      this.pending.set(false);
    }
  }

  private async publish(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.competitionAuthoring.publish(this.id());
      this.showNewStatus('Competition published.');
    } catch (failure) {
      this.showStatusError(serverMessage(failure, 'Could not publish the competition.'));
    } finally {
      this.pending.set(false);
    }
  }

  private async archive(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.competitionAuthoring.archive(this.id());
      this.showNewStatus('Competition archived.');
    } catch (failure) {
      this.showStatusError(serverMessage(failure, 'Could not archive the competition.'));
    } finally {
      this.pending.set(false);
    }
  }

  // A deleted competition has no page to show, so the administrator returns to the list.
  private async remove(): Promise<void> {
    this.pending.set(true);
    this.clearMessages();
    try {
      await this.competitionAuthoring.remove(this.id());
      await this.router.navigate(['/games/competitions']);
    } catch (failure) {
      this.showStatusError(serverMessage(failure, 'Could not delete the competition.'));
    } finally {
      this.pending.set(false);
    }
  }

  // The button that was clicked disappears, so the focus moves to the message.
  private showNewStatus(message: string): void {
    this.confirmingAction.set(null);
    this.statusSuccess.set(message);
    this.reloadCompetition();
    focusElement('status-success');
  }

  private showStatusError(message: string): void {
    this.confirmingAction.set(null);
    this.statusError.set(message);
    focusElement('status-error');
  }

  // The reloaded map has no highlighted pin, so its name is cleared too.
  private reloadCompetition(): void {
    this.pickedPlace.set(null);
    this.competition.reload();
  }

  // Every command starts by clearing the messages of the previous one.
  private clearMessages(): void {
    this.error.set(null);
    this.success.set(null);
    this.chainError.set(null);
    this.statusError.set(null);
    this.statusSuccess.set(null);
  }
}
