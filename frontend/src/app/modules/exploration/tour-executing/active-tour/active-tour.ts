import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, DestroyRef, computed, effect, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Analytics } from '../../../../shared/analytics/analytics';
import { UserPositionDto } from '../../../../shared/api/maps';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { serverMessage } from '../../../../shared/util/server-message';
import { ActiveTourDto, TourExecutionDto } from '../../api/exploration-api-types';
import { TourExecuting } from '../tour-executing';

const CHECK_INTERVAL_MS = 10_000;

@Component({
  imports: [LocationMap, RouterLink],
  selector: 'app-active-tour',
  styleUrl: './active-tour.scss',
  templateUrl: './active-tour.html',
})
export class ActiveTour {
  private readonly tourExecuting = inject(TourExecuting);
  private readonly router = inject(Router);
  private readonly analytics = inject(Analytics);

  protected readonly activeTour = httpResource<ActiveTourDto>(
    () => '/api/exploration/tour-executions/active',
  );
  protected readonly activeTourErrorStatus = computed(() => {
    const failure = this.activeTour.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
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

  // The street route runs from the position to the next key point, so it needs both.
  protected readonly locations = computed<MapLocation[]>(() => {
    const position = this.position();
    const nextKeyPoint = this.activeTour.value()?.nextKeyPoint ?? null;
    if (nextKeyPoint === null) {
      return [];
    }
    if (position === null) {
      return [nextKeyPoint.location];
    }
    return [position, nextKeyPoint.location];
  });

  // How far the next key point is in a straight line; null while either end is unknown.
  protected readonly distanceText = computed(() => {
    const position = this.position();
    const nextKeyPoint = this.activeTour.value()?.nextKeyPoint ?? null;
    if (position === null || nextKeyPoint === null) {
      return null;
    }
    const metres = distanceInMetres(position, nextKeyPoint.location);
    return metres < 1000 ? `${Math.round(metres)} m` : `${(metres / 1000).toFixed(1)} km`;
  });

  // What the page knew about the active tour just before the last check. The execution id
  // outlives the active tour, so the page knows where to go once the tour is over. The tour id
  // is kept because the execution read afterwards does not carry it.
  private readonly executionId = signal<string | null>(null);
  private readonly tourId = signal<string | null>(null);
  private readonly reachedCount = signal<number | null>(null);

  // A key point reached by the last check: the reloaded tour has more reached points than before.
  protected readonly reachedMessage = computed(() => {
    const known = this.reachedCount();
    if (known === null || !this.activeTour.hasValue()) {
      return null;
    }
    const reached = this.activeTour.value().reachedKeyPoints;
    if (reached.length <= known) {
      return null;
    }
    return `You reached ${reached[reached.length - 1].name}.`;
  });

  // The execution of a tour that is no longer active; null while the tour is active. While the
  // explorer leaves the tour with "Leave tour", abandon() decides where to go, so it stays null.
  protected readonly endedExecutionId = computed(() =>
    this.activeTourErrorStatus() === 404 && !this.abandonPending() ? this.executionId() : null,
  );
  // Read once the tour is over, because only its status tells a completed tour from an abandoned one.
  private readonly endedExecution = httpResource<TourExecutionDto>(() => {
    const executionId = this.endedExecutionId();
    return executionId === null
      ? undefined
      : '/api/exploration/tour-executions/' + encodeURIComponent(executionId);
  });
  // The effect below can run more than once, but the end of a tour is handled only once.
  private endHandled = false;

  protected readonly checkError = signal<string | null>(null);

  // "Leave tour" first asks for confirmation in its place.
  protected readonly confirmingLeave = signal(false);
  protected readonly abandonPending = signal(false);
  protected readonly abandonError = signal<string | null>(null);

  // Every 10 seconds the page asks the server whether the explorer has reached the next key
  // point, then reads the active tour again. The timer stops when the explorer leaves the page.
  constructor() {
    const timer = setInterval(() => void this.check(), CHECK_INTERVAL_MS);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));

    // When the active tour is gone (the last key point was reached, or the tour was abandoned
    // in another tab), the page reads that execution, records a completed tour and moves to the
    // execution's page. When the read fails, it only moves. The answers arrive in the resources,
    // not from the command, so effect() drives the router from them.
    effect(() => {
      const executionId = this.endedExecutionId();
      const tourId = this.tourId();
      const completed =
        this.endedExecution.hasValue() && this.endedExecution.value().status === 'Completed';
      const answered = this.endedExecution.hasValue() || this.endedExecution.error() !== undefined;
      if (executionId === null || !answered || this.endHandled) {
        return;
      }
      this.endHandled = true;
      if (completed && tourId !== null) {
        this.analytics.record('tour_completed', { tour_id: tourId });
      }
      void this.router.navigate(['/exploration/executions', executionId]);
    });
  }

  // The pin moves only after the server saves the position and the page reads it again.
  protected async setPosition(position: MapLocation): Promise<void> {
    this.positionError.set(null);
    try {
      await this.tourExecuting.setPosition(position);
      this.userPosition.reload();
    } catch (failure) {
      this.positionError.set(serverMessage(failure, 'Could not save your position.'));
    }
  }

  // The question and the button replace each other, so the focus moves to the new one after the
  // next render.
  protected askToLeave(): void {
    this.abandonError.set(null);
    this.confirmingLeave.set(true);
    requestAnimationFrame(() => document.getElementById('leave-question')?.focus());
  }

  protected stayOnTour(): void {
    this.confirmingLeave.set(false);
    requestAnimationFrame(() => document.getElementById('leave-tour')?.focus());
  }

  // A tourist on a trial has no purchased tour page, so they return to the public tour page.
  protected async abandon(active: ActiveTourDto): Promise<void> {
    this.abandonPending.set(true);
    this.abandonError.set(null);
    try {
      await this.tourExecuting.abandon();
      if (active.isPurchased) {
        await this.router.navigate(['/exploration/purchased', active.tourId]);
      } else {
        await this.router.navigate(['/exploration/tours', active.tourId]);
      }
    } catch (failure) {
      this.abandonError.set(serverMessage(failure, 'Could not leave the tour.'));
      this.activeTour.reload();
    } finally {
      this.abandonPending.set(false);
    }
  }

  protected reachedAt(iso: string): string {
    return new Date(iso).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
  }

  // Only a page that shows an active tour checks; while the explorer abandons it, there is
  // nothing left to check. A 404 means the tour is no longer active, which the reload shows.
  private async check(): Promise<void> {
    if (!this.activeTour.hasValue() || this.abandonPending()) {
      return;
    }
    const active = this.activeTour.value();
    this.executionId.set(active.executionId);
    this.tourId.set(active.tourId);
    this.reachedCount.set(active.reachedKeyPoints.length);
    try {
      await this.tourExecuting.check();
      this.checkError.set(null);
    } catch (failure) {
      if (!(failure instanceof HttpErrorResponse && failure.status === 404)) {
        this.checkError.set(serverMessage(failure, 'Could not check your position.'));
      }
    } finally {
      this.activeTour.reload();
    }
  }
}

// The haversine formula: the distance between two points on a sphere the size of the Earth.
function distanceInMetres(from: MapLocation, to: MapLocation): number {
  const radians = (degrees: number) => (degrees * Math.PI) / 180;
  const latitudeHalf = Math.sin(radians(to.latitude - from.latitude) / 2);
  const longitudeHalf = Math.sin(radians(to.longitude - from.longitude) / 2);
  const a =
    latitudeHalf ** 2 +
    Math.cos(radians(from.latitude)) * Math.cos(radians(to.latitude)) * longitudeHalf ** 2;
  return 2 * 6_371_000 * Math.asin(Math.sqrt(a));
}
