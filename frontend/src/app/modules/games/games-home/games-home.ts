import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../core/auth/auth';
import { UserPositionDto } from '../../../shared/api/maps';
import { PageResult } from '../../../shared/api/page-result';
import { LocationMap, MapLocation } from '../../../shared/map/location-map/location-map';
import { focusElement } from '../../../shared/util/focus-element';
import { TabTransition } from '../../../shared/util/tab-transition';
import {
  ActiveCompetitionDto,
  CurrentThematicChallengesToSolveDto,
  LocationChallengeToSolveDto,
  PublishedQuizDto,
  PublishedSocialChallengeDto,
} from '../api/games-api-types';
import { CompetitionLobbyGathering } from '../competition-lobby-gathering/competition-lobby-gathering';
import { LocationChallengeSolving } from '../location-challenge-solving/location-challenge-solving';
import { commandFailure, QuizPlaying } from '../quiz-playing/quiz-playing';
import { SocialChallengePlaying } from '../social-challenge-playing/social-challenge-playing';
import { CurrentThematicChallengeToSolveCard } from '../thematic-challenge-solving/current-thematic-challenge-to-solve-card/current-thematic-challenge-to-solve-card';

const PAGE_SIZE = 20;

type GamesTab = 'quizzes' | 'social' | 'location' | 'competitions';

@Component({
  imports: [CurrentThematicChallengeToSolveCard, LocationMap, RouterLink],
  selector: 'app-games-home',
  styleUrl: './games-home.scss',
  templateUrl: './games-home.html',
})
export class GamesHome {
  private readonly auth = inject(Auth);
  private readonly quizPlaying = inject(QuizPlaying);
  private readonly socialChallengePlaying = inject(SocialChallengePlaying);
  private readonly locationChallengeSolving = inject(LocationChallengeSolving);
  private readonly competitionLobbyGathering = inject(CompetitionLobbyGathering);
  private readonly router = inject(Router);
  private readonly tabTransition = inject(TabTransition);

  // The tab the route opens with (games.routes.ts); a click on a tab opens another one.
  readonly startTab = input<GamesTab>('quizzes');
  private readonly chosenTab = signal<GamesTab | null>(null);
  protected readonly tab = computed(() => this.chosenTab() ?? this.startTab());

  // The open tab's pill slides to the chosen tab (shared/util/tab-transition.ts).
  protected open(tab: GamesTab): void {
    this.tabTransition.run(() => this.chosenTab.set(tab));
  }

  protected readonly isAdministrator = computed(
    () => this.auth.user()?.roles.includes('administrator') ?? false,
  );

  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  // Only explorers solve thematic challenges, so the current weekly and monthly ones are read only for them.
  protected readonly currentThematicChallenges = httpResource<CurrentThematicChallengesToSolveDto>(
    () => (this.isExplorer() ? '/api/games/thematic-challenges/solving/current' : undefined),
  );

  protected readonly currentThematicChallengesErrorStatus = computed(() => {
    const failure = this.currentThematicChallenges.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // Only explorers play quizzes, so the published quizzes and the position are read only for them.
  protected readonly quizzes = httpResource<PageResult<PublishedQuizDto>>(() =>
    this.isExplorer() ? '/api/games/quizzes/published?page=1&pageSize=20' : undefined,
  );

  protected readonly quizzesErrorStatus = computed(() => {
    const failure = this.quizzes.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly quizList = computed(() =>
    this.quizzes.hasValue() ? this.quizzes.value().items : [],
  );

  protected readonly quizLocations = computed<MapLocation[]>(() =>
    this.quizList().map((quiz) => ({
      latitude: quiz.location.latitude,
      longitude: quiz.location.longitude,
    })),
  );

  // Only explorers play social challenges, so the published challenges are read only for them.
  protected readonly socialChallenges = httpResource<PageResult<PublishedSocialChallengeDto>>(() =>
    this.isExplorer() ? '/api/games/social-challenges/published?page=1&pageSize=20' : undefined,
  );

  protected readonly socialChallengesErrorStatus = computed(() => {
    const failure = this.socialChallenges.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly socialChallengeList = computed(() =>
    this.socialChallenges.hasValue() ? this.socialChallenges.value().items : [],
  );

  protected readonly socialChallengeLocations = computed<MapLocation[]>(() =>
    this.socialChallengeList().map((challenge) => ({
      latitude: challenge.latitude,
      longitude: challenge.longitude,
    })),
  );

  // Only explorers solve location challenges, so they are read only for them.
  protected readonly locationPage = signal(1);
  protected readonly locationChallenges = httpResource<PageResult<LocationChallengeToSolveDto>>(
    () =>
      this.isExplorer()
        ? `/api/games/location-challenges/solving?page=${this.locationPage()}&pageSize=${PAGE_SIZE}`
        : undefined,
  );

  protected readonly locationChallengesErrorStatus = computed(() => {
    const failure = this.locationChallenges.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly locationChallengeList = computed(() =>
    this.locationChallenges.hasValue() ? this.locationChallenges.value().items : [],
  );

  protected readonly locationPageCount = computed(() =>
    this.locationChallenges.hasValue()
      ? Math.ceil(this.locationChallenges.value().totalCount / PAGE_SIZE)
      : 0,
  );

  protected readonly startLocations = computed<MapLocation[]>(() =>
    this.locationChallengeList().map((challenge) => ({
      latitude: challenge.startLatitude,
      longitude: challenge.startLongitude,
    })),
  );

  // Only explorers gather in lobbies, so the active competitions are read only for them.
  protected readonly competitionPage = signal(1);
  protected readonly competitions = httpResource<PageResult<ActiveCompetitionDto>>(() =>
    this.isExplorer()
      ? `/api/games/competitions/active?page=${this.competitionPage()}&pageSize=${PAGE_SIZE}`
      : undefined,
  );

  protected readonly competitionsErrorStatus = computed(() => {
    const failure = this.competitions.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  protected readonly competitionList = computed(() =>
    this.competitions.hasValue() ? this.competitions.value().items : [],
  );

  protected readonly competitionPageCount = computed(() =>
    this.competitions.hasValue() ? Math.ceil(this.competitions.value().totalCount / PAGE_SIZE) : 0,
  );

  protected readonly gatheringLocations = computed<MapLocation[]>(() =>
    this.competitionList().map((competition) => ({
      latitude: competition.gatheringLatitude,
      longitude: competition.gatheringLongitude,
    })),
  );

  // The one map of the page shows what the open tab lists.
  protected readonly mapLocations = computed<MapLocation[]>(() => {
    switch (this.tab()) {
      case 'quizzes':
        return this.quizLocations();
      case 'social':
        return this.socialChallengeLocations();
      case 'location':
        return this.startLocations();
      case 'competitions':
        return this.gatheringLocations();
    }
  });

  // The explorer's saved position. While it loads or when reading fails, the map draws no pin.
  protected readonly userPosition = httpResource<UserPositionDto>(() =>
    this.isExplorer() ? '/api/maps/user-positions/me' : undefined,
  );

  protected readonly position = computed<MapLocation | null>(() => {
    if (!this.userPosition.hasValue()) {
      return null;
    }
    const position = this.userPosition.value();
    return { latitude: position.latitude, longitude: position.longitude };
  });

  // Only 404 means the explorer has not set a position yet; 401 or 500 do not.
  protected readonly positionMissing = computed(() => {
    const failure = this.userPosition.error();
    return failure instanceof HttpErrorResponse && failure.status === 404;
  });

  protected readonly positionError = signal<string | null>(null);

  // Nothing starts without a position, so the map is open on every visit.
  protected readonly mapOpen = signal(true);

  protected readonly pending = signal(false);
  // The failed activation, shown on the card of the quiz the explorer tried to start.
  protected readonly startError = signal<{ quizId: string; message: string } | null>(null);
  // The failed activation, shown on the card of the social challenge the explorer tried to activate.
  protected readonly activateError = signal<{ challengeId: string; message: string } | null>(null);

  // The failed activation, shown on the card of the location challenge.
  protected readonly locationError = signal<{ challengeId: string; message: string } | null>(null);

  // The failed opening of a lobby, shown on the card of the competition.
  protected readonly lobbyError = signal<{ competitionId: string; message: string } | null>(null);

  constructor() {
    // Administrators do not play, so Games opens on the quizzes they manage.
    if (this.isAdministrator()) {
      this.router.navigate(['/games/quizzes'], { replaceUrl: true });
    }
  }

  protected isCompleted(quiz: PublishedQuizDto): boolean {
    return quiz.isSolved && quiz.correctAnswerCount === quiz.questionCount;
  }

  // Opens the map and takes the explorer to it, from a card that could not start without a position.
  protected goToMap(): void {
    this.mapOpen.set(true);
    focusElement('position-map');
  }

  // The server accepts a start only from a position younger than 30 seconds. The one the explorer
  // set on this page is sent again before every start, so reading the page does not make it too old.
  private readonly positionSetHere = signal<MapLocation | null>(null);

  // The pin moves only once the server has saved the position and the page has read it again.
  protected async setPosition(position: MapLocation): Promise<void> {
    this.positionError.set(null);
    try {
      await this.quizPlaying.setPosition(position);
      this.positionSetHere.set(position);
      this.userPosition.reload();
    } catch (error) {
      this.positionError.set(commandFailure(error));
    }
  }

  private async refreshPosition(): Promise<void> {
    const position = this.positionSetHere();
    if (position !== null) {
      await this.quizPlaying.setPosition(position);
    }
  }

  protected async start(quizId: string): Promise<void> {
    this.pending.set(true);
    this.startError.set(null);
    try {
      await this.refreshPosition();
      await this.quizPlaying.activate(quizId);
      await this.router.navigate(['/games/quizzes', quizId, 'play']);
    } catch (error) {
      this.startError.set({ quizId, message: commandFailure(error) });
    } finally {
      this.pending.set(false);
    }
  }

  protected async activate(challengeId: string): Promise<void> {
    this.pending.set(true);
    this.activateError.set(null);
    try {
      await this.refreshPosition();
      await this.socialChallengePlaying.activate(challengeId);
      await this.router.navigate(['/games/challenges', challengeId, 'play']);
    } catch (error) {
      this.activateError.set({ challengeId, message: commandFailure(error) });
    } finally {
      this.pending.set(false);
    }
  }

  protected async activateLocation(challengeId: string): Promise<void> {
    this.pending.set(true);
    this.locationError.set(null);
    try {
      await this.refreshPosition();
      await this.locationChallengeSolving.activate(challengeId);
      await this.router.navigate(['/games/location-challenges', challengeId, 'play']);
    } catch (error) {
      this.locationError.set({ challengeId, message: commandFailure(error) });
    } finally {
      this.pending.set(false);
    }
  }

  // A lobby is opened from anywhere, so the position is not sent. The usual reason for a refusal is
  // that somebody else has just opened one, so the list is read again to show it.
  protected async openLobby(competitionId: string): Promise<void> {
    this.pending.set(true);
    this.lobbyError.set(null);
    try {
      const lobbyId = await this.competitionLobbyGathering.open(competitionId);
      await this.router.navigate(['/games/lobbies', lobbyId]);
    } catch (error) {
      this.lobbyError.set({ competitionId, message: commandFailure(error) });
      this.competitions.reload();
    } finally {
      this.pending.set(false);
    }
  }
}
