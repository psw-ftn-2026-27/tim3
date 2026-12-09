import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { UserPositionDto } from '../../../../shared/api/maps';
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';
import { serverMessage } from '../../../../shared/util/server-message';
import { ActiveTourDto } from '../../api/exploration-api-types';
import { TourExecuting } from '../tour-executing';

@Component({
  imports: [LocationMap, RouterLink],
  selector: 'app-active-tour',
  styleUrl: './active-tour.scss',
  templateUrl: './active-tour.html',
})
export class ActiveTour {
  private readonly tourExecuting = inject(TourExecuting);
  private readonly router = inject(Router);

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

  protected readonly abandonPending = signal(false);
  protected readonly abandonError = signal<string | null>(null);

  // The pin moves only after the server saves the position and the page reads it again.
  protected async setPosition(position: MapLocation): Promise<void> {
    this.positionError.set(null);
    try {
      await this.tourExecuting.setPosition(position);
      this.userPosition.reload();
    } catch (failure) {
      this.positionError.set(serverMessage(failure, 'Pozicija nije mogla da se sačuva.'));
    }
  }

  protected async abandon(tourId: string): Promise<void> {
    this.abandonPending.set(true);
    this.abandonError.set(null);
    try {
      await this.tourExecuting.abandon();
      await this.router.navigate(['/exploration/purchased', tourId]);
    } catch (failure) {
      this.abandonError.set(serverMessage(failure, 'Tura nije mogla da se napusti.'));
      this.activeTour.reload();
    } finally {
      this.abandonPending.set(false);
    }
  }
}
