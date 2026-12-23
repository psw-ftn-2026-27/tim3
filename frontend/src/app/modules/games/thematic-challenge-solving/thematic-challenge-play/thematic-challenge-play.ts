import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { UserPositionDto } from '../../../../shared/api/maps';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { focusElement } from '../../../../shared/util/focus-element';
import { serverMessage } from '../../../../shared/util/server-message';
import { ChainChallengeToSolveDto, ThematicChallengePlayDto } from '../../api/games-api-types';
import { ThematicChallengeSolving } from '../thematic-challenge-solving';
import { TimeLeft } from '../time-left/time-left';

// How far from the centre the challenges sit, in percent of the circle's width.
const CIRCLE_RADIUS_PERCENT = 38;

@Component({
  imports: [LocationMap, RouterLink, TimeLeft],
  selector: 'app-thematic-challenge-play',
  styleUrl: './thematic-challenge-play.scss',
  templateUrl: './thematic-challenge-play.html',
})
export class ThematicChallengePlay {
  private readonly thematicChallengeSolving = inject(ThematicChallengeSolving);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly play = httpResource<ThematicChallengePlayDto>(
    () => `/api/games/thematic-challenges/solving/${this.id()}`,
  );

  protected readonly playErrorStatus = computed(() => {
    const failure = this.play.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // Every challenge of the chain with its number and its place around the centre, starting at the top.
  protected readonly circle = computed(() => {
    const chain = this.play.value()?.chain ?? [];
    return chain.map((challenge, index) => {
      const angle = ((index / chain.length) * 360 - 90) * (Math.PI / 180);
      return {
        challenge,
        number: index + 1,
        left: 50 + CIRCLE_RADIUS_PERCENT * Math.cos(angle),
        top: 50 + CIRCLE_RADIUS_PERCENT * Math.sin(angle),
      };
    });
  });

  protected readonly solvedCount = computed(
    () =>
      (this.play.value()?.chain ?? []).filter((challenge) => challenge.state === 'Solved').length,
  );

  // Only an active social challenge can be deactivated, so its deactivation stands under the circle.
  protected readonly activeSocialChallenge = computed(
    () =>
      (this.play.value()?.chain ?? []).find(
        (challenge) => challenge.state === 'Active' && challenge.type === 'SocialChallenge',
      ) ?? null,
  );

  // A published challenge always has a location, so the pins carry the same numbers as the circle.
  protected readonly locations = computed<MapLocation[]>(() => {
    const locations: MapLocation[] = [];
    for (const challenge of this.play.value()?.chain ?? []) {
      if (challenge.location !== null) {
        locations.push({
          latitude: challenge.location.latitude,
          longitude: challenge.location.longitude,
        });
      }
    }
    return locations;
  });

  // The explorer's saved position. While it loads or when reading fails, the map draws no pin.
  protected readonly userPosition = httpResource<UserPositionDto>(
    () => '/api/maps/user-positions/me',
  );

  protected readonly position = computed<MapLocation | null>(() => {
    if (!this.userPosition.hasValue()) {
      return null;
    }
    const position = this.userPosition.value();
    return { latitude: position.latitude, longitude: position.longitude };
  });

  // Only 404 means that the explorer has not set a position yet.
  protected readonly positionMissing = computed(() => {
    const failure = this.userPosition.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });

  protected readonly positionError = signal<string | null>(null);

  // The server accepts a start only from a position younger than 30 seconds. The one the explorer
  // set on this page is sent again before every start, so reading the page does not make it too old.
  private readonly positionSetHere = signal<MapLocation | null>(null);

  protected readonly pending = signal(false);
  // A refused start, shown under the challenge the explorer clicked.
  protected readonly startError = signal<{ challengeId: string; message: string } | null>(null);
  // A refused deactivation, shown under its button.
  protected readonly error = signal<string | null>(null);
  // Deactivating releases the challenge for the explorers who joined it, so the circle first asks for confirmation.
  protected readonly confirmingDeactivate = signal(false);

  // The pin moves only after the server saves the position and the page reads it again.
  protected async setPosition(position: MapLocation): Promise<void> {
    this.positionError.set(null);
    try {
      await this.thematicChallengeSolving.setPosition(position);
      this.positionSetHere.set(position);
      this.userPosition.reload();
    } catch (failure) {
      this.positionError.set(serverMessage(failure, 'Could not save your position.'));
    }
  }

  // A click on a challenge's circle starts it by the rules of its type and leads to that type's page. The type's
  // activation also makes it the active challenge in the chain, so a refusal (too far, no position) changes
  // nothing and shows the server's message under the clicked challenge.
  protected async choose(challenge: ChainChallengeToSolveDto): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    this.startError.set(null);
    this.confirmingDeactivate.set(false);
    try {
      const position = this.positionSetHere();
      if (position !== null) {
        await this.thematicChallengeSolving.setPosition(position);
      }
      switch (challenge.type) {
        case 'Quiz':
          await this.thematicChallengeSolving.activateQuiz(challenge.id);
          await this.router.navigate(['/games/quizzes', challenge.id, 'play']);
          break;
        case 'SocialChallenge':
          await this.thematicChallengeSolving.activateSocialChallenge(challenge.id);
          await this.router.navigate(['/games/challenges', challenge.id, 'play']);
          break;
        case 'LocationChallenge':
          await this.thematicChallengeSolving.activateLocationChallenge(challenge.id);
          await this.router.navigate(['/games/location-challenges', challenge.id, 'play']);
          break;
      }
    } catch (failure) {
      this.startError.set({
        challengeId: challenge.id,
        message: serverMessage(failure, 'Could not start the challenge.'),
      });
      focusElement('challenge-' + challenge.id);
    } finally {
      this.pending.set(false);
    }
  }

  protected goToMap(): void {
    focusElement('position-map');
  }

  protected askToDeactivate(): void {
    this.error.set(null);
    this.confirmingDeactivate.set(true);
  }

  protected cancelDeactivate(): void {
    this.confirmingDeactivate.set(false);
  }

  protected async confirmDeactivate(): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.thematicChallengeSolving.deactivate(this.id());
      this.play.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not deactivate the challenge.'));
    } finally {
      this.confirmingDeactivate.set(false);
      this.pending.set(false);
    }
  }

  // The type as the explorer reads it.
  protected typeName(challenge: ChainChallengeToSolveDto): string {
    switch (challenge.type) {
      case 'Quiz':
        return 'Quiz';
      case 'SocialChallenge':
        return 'Social challenge';
      case 'LocationChallenge':
        return 'Location challenge';
    }
  }
}
