import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form, validate } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { NeighbourhoodDto } from '../../shared/api/maps';
import { LocationMap, MapArea, MapLocation } from '../../shared/map/location-map/location-map';
import { focusElement } from '../../shared/util/focus-element';
import { serverMessage } from '../../shared/util/server-message';
import { Auth } from '../auth/auth';
import { NeighbourhoodAuthoring } from './neighbourhood-authoring';

const MAX_POINTS = 30;

// A click or a dragged point this close to a point of another neighbourhood takes that point.
const NEAR_IN_METRES = 50;

const METRES_PER_DEGREE = 111_320;

// Where the administrator divides the city into neighbourhoods: draws a new one on the map, moves
// the points of an existing one, or deletes it.
@Component({
  imports: [FormField, LocationMap, RouterLink],
  selector: 'app-neighbourhoods',
  styleUrl: './neighbourhoods.scss',
  templateUrl: './neighbourhoods.html',
})
export class Neighbourhoods {
  protected readonly auth = inject(Auth);
  private readonly neighbourhoodAuthoring = inject(NeighbourhoodAuthoring);

  // The server gives the neighbourhoods to every logged-in user, so the page checks the role itself.
  protected readonly isAdministrator = computed(
    () => this.auth.user()?.roles.includes('administrator') ?? false,
  );

  protected readonly neighbourhoods = httpResource<NeighbourhoodDto[]>(() =>
    this.isAdministrator() ? '/api/maps/neighbourhoods' : undefined,
  );
  protected readonly neighbourhoodsErrorStatus = computed(() => {
    const failure = this.neighbourhoods.error();
    return failure instanceof HttpErrorResponse ? failure.status : null;
  });

  // The one action in progress; until it ends, the buttons that start another are disabled.
  protected readonly action = signal<'add' | 'edit' | 'delete' | null>(null);
  // The neighbourhood being edited or deleted; null while adding.
  protected readonly chosen = signal<NeighbourhoodDto | null>(null);
  protected readonly drawing = computed(() => this.action() === 'add' || this.action() === 'edit');

  protected readonly form = form(signal({ name: '' }), (path) => {
    validate(path.name, ({ value }) =>
      value().trim() === '' ? { kind: 'required', message: 'Name is required.' } : null,
    );
  });
  // The points of the boundary being drawn, in order; empty while nothing is drawn.
  protected readonly points = signal<MapLocation[]>([]);
  // The map limits only adding, because editing never adds a point.
  protected readonly maxPins = computed(() => (this.action() === 'add' ? MAX_POINTS : null));

  protected readonly pending = signal(false);
  protected readonly pointError = signal<string | null>(null);
  protected readonly saveError = signal<string | null>(null);
  protected readonly deleteError = signal<string | null>(null);

  // The neighbourhoods the drawn one must fit among; the edited one is not its own neighbour.
  private readonly neighbours = computed(() => {
    const all = this.neighbourhoods.hasValue() ? this.neighbourhoods.value() : [];
    return this.action() === 'edit' ? all.filter(({ id }) => id !== this.chosen()?.id) : all;
  });

  // The saved neighbourhoods and, once it has three points, the one being drawn.
  protected readonly areas = computed<MapArea[]>(() => {
    const areas = this.neighbours().map((neighbourhood) => ({
      boundary: neighbourhood.points,
      color: 'var(--color-text-muted)',
      label: neighbourhood.name,
      highlighted: false,
    }));
    if (this.points().length >= 3) {
      areas.push({
        boundary: this.points(),
        color: 'var(--color-accent)',
        label: this.chosen()?.name ?? 'New neighbourhood',
        highlighted: true,
      });
    }
    return areas;
  });

  protected openAdd(): void {
    this.openForm('add', null);
  }

  protected openEdit(neighbourhood: NeighbourhoodDto): void {
    this.openForm('edit', neighbourhood);
  }

  protected openDelete(neighbourhood: NeighbourhoodDto): void {
    this.deleteError.set(null);
    this.chosen.set(neighbourhood);
    this.action.set('delete');
    focusElement('confirm-delete');
  }

  // Ends the action in progress without saving.
  protected close(): void {
    this.action.set(null);
    this.chosen.set(null);
    this.points.set([]);
  }

  // The map reports the whole sequence after a click or a drag; exactly one point in it is new.
  protected changePoints(reported: MapLocation[]): void {
    const current = this.points();
    // Editing moves the points, but does not add any.
    if (this.action() === 'edit' && reported.length > current.length) {
      return;
    }

    const changedIndex = reported.findIndex((point, i) => point !== current[i]);
    const changed = reported[changedIndex];
    const nearPoint = nearestPoint(
      changed,
      this.neighbours().flatMap((neighbour) => neighbour.points),
    );
    const around = this.neighbours().find((neighbour) => isInside(changed, neighbour.points));

    if (nearPoint === null && around !== undefined) {
      this.pointError.set(
        `A point cannot be inside ${around.name}. Place it outside, or near one of its points to share that point.`,
      );
      // The map has already moved a dragged pin. A new array makes it draw the pins again, so the
      // pin goes back to its place.
      this.points.set([...current]);
      return;
    }
    this.pointError.set(null);
    this.points.set(
      reported.map((point, i) => (i === changedIndex ? (nearPoint ?? changed) : point)),
    );
  }

  protected undoLastPoint(): void {
    this.pointError.set(null);
    this.points.update((points) => points.slice(0, -1));
  }

  // A refused save keeps the form and the drawing, so the administrator can correct them.
  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    if (this.pending()) {
      return;
    }
    if (!this.form().valid()) {
      this.form().markAsTouched();
      focusElement('neighbourhood-name');
      return;
    }

    const dto = { name: this.form.name().value(), points: this.points() };
    const edited = this.chosen();
    this.pending.set(true);
    this.pointError.set(null);
    this.saveError.set(null);
    try {
      if (edited === null) {
        await this.neighbourhoodAuthoring.add(dto);
      } else {
        await this.neighbourhoodAuthoring.change(edited.id, dto);
      }
      this.close();
      this.neighbourhoods.reload();
    } catch (failure) {
      this.saveError.set(serverMessage(failure, 'Could not save the neighbourhood.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async delete(neighbourhood: NeighbourhoodDto): Promise<void> {
    this.pending.set(true);
    try {
      await this.neighbourhoodAuthoring.delete(neighbourhood.id);
    } catch (failure) {
      this.deleteError.set(serverMessage(failure, `Could not delete ${neighbourhood.name}.`));
    } finally {
      this.pending.set(false);
      this.close();
      // Also after a failure, because the neighbourhood may have been deleted in the meantime.
      this.neighbourhoods.reload();
    }
  }

  private openForm(action: 'add' | 'edit', neighbourhood: NeighbourhoodDto | null): void {
    this.pointError.set(null);
    this.saveError.set(null);
    this.deleteError.set(null);
    this.form().reset({ name: neighbourhood?.name ?? '' });
    this.points.set(neighbourhood?.points ?? []);
    this.chosen.set(neighbourhood);
    this.action.set(action);
    // Drawing starts on the map, and its messages show right below it.
    focusElement('neighbourhood-map');
  }
}

// The closest of the given points, or null when none is near.
function nearestPoint(place: MapLocation, points: MapLocation[]): MapLocation | null {
  let nearest: MapLocation | null = null;
  let shortest = NEAR_IN_METRES;
  for (const point of points) {
    const distance = distanceInMetres(place, point);
    if (distance <= shortest) {
      nearest = point;
      shortest = distance;
    }
  }
  return nearest;
}

// Treats the ground as flat, which is accurate enough for places this close.
function distanceInMetres(first: MapLocation, second: MapLocation): number {
  const height = (first.latitude - second.latitude) * METRES_PER_DEGREE;
  const width =
    (first.longitude - second.longitude) *
    METRES_PER_DEGREE *
    Math.cos((first.latitude * Math.PI) / 180);
  return Math.hypot(height, width);
}

// A place is inside when a line from it towards the east crosses the boundary an odd number of times.
function isInside(place: MapLocation, boundary: MapLocation[]): boolean {
  const crossings = boundary.filter((start, i) => {
    const end = boundary[(i + 1) % boundary.length];
    if (start.latitude > place.latitude === end.latitude > place.latitude) {
      return false;
    }
    const part = (place.latitude - start.latitude) / (end.latitude - start.latitude);
    return place.longitude < start.longitude + part * (end.longitude - start.longitude);
  });
  return crossings.length % 2 === 1;
}
