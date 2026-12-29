import { httpResource } from '@angular/common/http';
import {
  Component,
  DestroyRef,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import * as L from 'leaflet';
import { Theme } from '../../../core/theme/theme';
import { WalkingRouteDto } from '../../api/maps';

export interface MapLocation {
  latitude: number;
  longitude: number;
}

// How the route is shown: no route, straight lines, or along the streets.
export type RouteKind = 'none' | 'straight' | 'streets';

// A circle around a centre, with its radius in metres measured along the Earth's surface.
export interface MapCircle {
  center: MapLocation;
  radiusInMetres: number;
}

// An area on the map. The page decides what its colour, label and highlighting mean.
export interface MapArea {
  // The corners in order, at least three; the map closes the line itself.
  boundary: MapLocation[];
  // Any CSS colour.
  color: string;
  label: string;
  highlighted: boolean;
}

// The OpenStreetMap basemap needs no account or key and works on any domain.
const TILES_URL = 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
const TILES_ATTRIBUTION =
  '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors';

// A CSS filter on the tiles follows the site's theme: in the light theme the colours are muted
// to soft greys, and in the dark theme they are inverted to a dark map. Either way the accent
// colour of the route and circle stands out.
const LIGHT_TILES_FILTER = 'grayscale(0.8) brightness(1.04) contrast(0.9)';
const DARK_TILES_FILTER =
  'invert(1) hue-rotate(180deg) grayscale(0.8) brightness(0.85) contrast(0.9)';

// With no locations the map shows Novi Sad.
const DEFAULT_CENTER = L.latLng(45.2671, 19.8335);
const DEFAULT_ZOOM = 12;
const MAX_FIT_ZOOM = 15;

// Areas and their labels have their own layers on the map. leaflet.css puts the layers that hold
// pins, the route and the circle at 400 and above, so everything else is drawn over the areas.
const AREAS_PANE = 'areas';
const AREAS_Z_INDEX = '350';
const AREA_LABELS_PANE = 'area-labels';
const AREA_LABELS_Z_INDEX = '360';

// How long the message about the maximum number of pins stays visible.
const LIMIT_MESSAGE_MS = 3000;

@Component({
  selector: 'app-location-map',
  styleUrl: './location-map.scss',
  templateUrl: './location-map.html',
})
export class LocationMap {
  private readonly host: HTMLElement = inject(ElementRef).nativeElement;
  // Approved exception: the map reads the theme to pick light or dark tiles.
  private readonly theme = inject(Theme);

  readonly locations = input<MapLocation[]>([]);
  readonly route = input<RouteKind>('none');
  // Choosing a sequence: a click on the map adds a pin, dragging moves it, a click on a pin removes it.
  readonly selectable = input(false);
  // The largest number of pins in the sequence; null means no limit.
  readonly maxPins = input<number | null>(null);
  // Setting the position is offered only by a page that asks for it; by default the map does not offer it.
  readonly positionSettable = input(false);
  // Click mode: while on (and setting is offered), a click reports the position instead of changing the sequence.
  readonly settingPosition = input(false);
  // The user's saved position; null while it is unknown or does not exist.
  readonly position = input<MapLocation | null>(null);
  // The page reports that the server knows the user has not set a position yet. While the
  // position is loading or reading it fails, this stays false, so the map does not claim it is missing.
  readonly positionMissing = input(false);
  // The circle the map draws; null means no circle. The page sets the radius.
  readonly circle = input<MapCircle | null>(null);
  // Click mode: while on, a click on the map reports the circle's centre instead of changing the sequence.
  // Setting the position wins, so while it is on a click does not report a centre.
  readonly pickingCircle = input(false);
  // Picking a pin: a click on a pin highlights it and reports its index. Together with selectable,
  // the pins stay numbered and draggable, and a click on one reports its index instead of removing
  // it. Setting the position wins, so while it is on no index is reported.
  readonly pickingPin = input(false);
  // The areas the map draws under everything else. The page sets their colours, labels and highlighting.
  readonly areas = input<MapArea[]>([]);
  // Click mode: while on, a click on an area reports its index instead of changing the sequence.
  // Setting the position and picking a circle win, so while one of them is on no index is reported.
  readonly pickingArea = input(false);
  // While on, the map keeps the view the user set whatever the page passes, because the page itself
  // corrects or redraws what the user is drawing. The first drawing still frames everything.
  readonly keepView = input(false);

  readonly routeLength = output<number>();
  readonly routeNotAlongStreets = output<void>();
  // The whole new sequence after every add, remove, and release of a dragged pin. The component
  // does not keep the sequence: the page writes it into its signal and passes it back through locations.
  readonly locationsChange = output<MapLocation[]>();
  // Where the user clicked while setting the position. The component does not keep the position:
  // the page sends it to the server, reads it again, and passes it back through position.
  readonly positionSet = output<MapLocation>();
  // Where the user clicked while picking a circle. The component does not keep the centre:
  // the page writes it into its signal and passes it back through circle.
  readonly circleCenterSet = output<MapLocation>();
  // The index of the picked location in the locations array the page passed, not its coordinates.
  // The page finds its entity through the index.
  readonly pinPicked = output<number>();
  // The index of the clicked area in the areas array the page passed. The map does not highlight
  // the area by itself: the page does it through areas.
  readonly areaPicked = output<number>();

  protected readonly showPositionMissing = computed(
    () => this.positionSettable() && this.positionMissing(),
  );

  // The "Show all" button appears only when there is something to frame.
  protected readonly hasContent = computed(
    () =>
      this.locations().length > 0 ||
      this.position() !== null ||
      this.circle() !== null ||
      this.areas().length > 0,
  );

  // The highlighted pin while picking a pin; null until one is picked or when new locations arrive.
  // A plain field, not a signal: only drawing reads it, so a click on a pin must not redraw the map.
  private pickedPin: number | null = null;

  protected readonly limitReached = signal(false);
  private limitMessageTimer: ReturnType<typeof setTimeout> | undefined;

  // Approved exception: the component reads the street route itself, only while that route is
  // chosen and there are at least two locations. Without a URL (undefined) no request is sent.
  private readonly walkingRoute = httpResource<WalkingRouteDto>(() => {
    const locations = this.locations();
    if (this.route() !== 'streets' || locations.length < 2) {
      return undefined;
    }
    return walkingRouteUrl(locations);
  });

  // While the street route is on its way, the map says so, because until then only pins are shown.
  protected readonly findingStreetRoute = computed(
    () =>
      this.route() === 'streets' && this.locations().length >= 2 && this.walkingRoute.isLoading(),
  );

  // Any error from the request (no route found, the service does not answer, the user is not
  // logged in) means the route is not along the streets, so straight lines are drawn.
  protected readonly notAlongStreets = computed(
    () =>
      this.route() === 'streets' &&
      this.locations().length >= 2 &&
      this.walkingRoute.status() === 'error',
  );

  // What the previous drawing showed, so the next one can tell whether it got new things to show.
  private previouslyShown: {
    locations: MapLocation[];
    position: MapLocation | null;
    circle: MapCircle | null;
    areas: MapArea[];
  } | null = null;

  // The last sequence this map reported. When the page passes it back, the change came from
  // the user's click or drag on the visible map, so the map keeps the view.
  private reportedLocations: MapLocation[] | null = null;

  // The map is made once, on the first drawing, and lives as long as the component, so its tiles
  // are not loaded again and the map does not flicker. Every drawing only replaces the pins,
  // route, circle and areas, which all live in one layer group.
  private map: L.Map | null = null;
  private readonly layers = L.layerGroup();
  // What a click on the empty map does in the current click mode; null when it does nothing.
  private onMapClick: ((point: L.LatLng) => void) | null = null;

  constructor() {
    // Leaflet draws outside the component tree, so effect() redraws the map when the inputs,
    // the server's answer, or the theme change.
    effect(() => {
      const locations = this.locations();
      const position = this.position();
      const circle = this.circle();
      const areas = this.areas();
      this.draw(
        locations,
        this.route(),
        this.selectable(),
        position,
        circle,
        areas,
        this.theme.dark(),
      );
      this.previouslyShown = { locations, position, circle, areas };
    });
    inject(DestroyRef).onDestroy(() => this.map?.remove());
  }

  // Frames all pins, the position pin, the whole circle and all areas again.
  protected showAll(event: MouseEvent): void {
    // The button sits on top of the map, so its click must not also reach the map (it would add a pin).
    event.stopPropagation();
    if (this.map !== null) {
      this.frame(this.map, this.locations(), this.position(), this.circle(), this.areas());
    }
  }

  private draw(
    locations: MapLocation[],
    route: RouteKind,
    selectable: boolean,
    position: MapLocation | null,
    circle: MapCircle | null,
    areas: MapArea[],
    dark: boolean,
  ): void {
    // New locations clear the highlighted pin, while redrawing the same locations keeps it.
    if (this.previouslyShown === null || this.previouslyShown.locations !== locations) {
      this.pickedPin = null;
    }

    const map = this.map ?? this.createMap();
    this.layers.clearLayers();
    // Leaflet builds its panes outside the template, so the filter is set inline on the tile pane.
    map.getPane('tilePane')!.style.filter = dark ? DARK_TILES_FILTER : LIGHT_TILES_FILTER;

    if (!this.keepsView(locations, position, circle, areas)) {
      this.frame(map, locations, position, circle, areas);
    }

    // While setting the position, a click reports the position, and the sequence's pins are
    // only shown, so a click on them goes to the map.
    const settingPosition = this.positionSettable() && this.settingPosition();
    // While picking a circle, a click reports the centre, and the sequence's pins are also only shown.
    const pickingCircle = !settingPosition && this.pickingCircle();
    // While picking an area, a click on an area reports its index and a click elsewhere does nothing.
    // The pins then take clicks without acting on them, so a click on a pin does not pick the area under it.
    const pickingArea = !settingPosition && !pickingCircle && this.pickingArea();
    const editable = !settingPosition && !pickingCircle && !pickingArea;
    if (settingPosition) {
      this.onMapClick = (point) => this.positionSet.emit(toMapLocation(point));
    } else if (pickingCircle) {
      this.onMapClick = (point) => this.circleCenterSet.emit(toMapLocation(point));
    } else if (selectable && !pickingArea) {
      this.onMapClick = (point) => this.addLocation(point);
    } else {
      this.onMapClick = null;
    }
    areas.forEach((area, i) => this.addArea(area, i, pickingArea));
    if (position !== null) {
      this.addPositionPin(toLatLng(position), pickingArea);
    }

    const points = locations.map(toLatLng);
    const color = getComputedStyle(this.host).getPropertyValue('--color-accent');
    if (circle !== null) {
      // The circle does not take clicks, so a click inside it goes to the map.
      L.circle(toLatLng(circle.center), {
        className: 'map-circle',
        color,
        interactive: false,
        radius: circle.radiusInMetres,
      }).addTo(this.layers);
    }
    // Picking a pin also works together with picking a circle: a click on a pin does not reach
    // the map, so it does not report a centre.
    const pickingPin = !selectable && !settingPosition && this.pickingPin();
    if (selectable) {
      points.forEach((point, i) => this.addNumberedPin(point, i, editable, pickingArea));
    } else if (pickingPin) {
      this.addPickablePins(points);
    } else {
      for (const point of points) {
        L.circleMarker(point, { className: 'map-pin', color, radius: 8 }).addTo(this.layers);
      }
    }

    if (route === 'none') {
      return;
    }
    // While picking an area, a click on the route goes to the area under it.
    const line = { className: 'map-route', color, interactive: !pickingArea };
    if (points.length < 2) {
      this.routeLength.emit(0);
      return;
    }

    if (route === 'straight' || this.notAlongStreets()) {
      L.polyline(points, line).addTo(this.layers);
      this.routeLength.emit(lengthInKilometres(points));
      if (route === 'streets') {
        this.routeNotAlongStreets.emit();
      }
      return;
    }

    // Along the streets: until the answer arrives, only the pins are shown.
    if (this.walkingRoute.hasValue()) {
      const walkingRoute = this.walkingRoute.value();
      L.polyline(walkingRoute.points.map(toLatLng), line).addTo(this.layers);
      this.routeLength.emit(walkingRoute.lengthInKilometres);
    }
  }

  // Makes the map with its tiles and the layer group for everything drawn on it.
  private createMap(): L.Map {
    const map = L.map(this.host);
    L.tileLayer(TILES_URL, { attribution: TILES_ATTRIBUTION, maxZoom: 19 }).addTo(map);
    map.createPane(AREAS_PANE).style.zIndex = AREAS_Z_INDEX;
    map.createPane(AREA_LABELS_PANE).style.zIndex = AREA_LABELS_Z_INDEX;
    this.layers.addTo(map);
    // One click handler for the map's whole life; what a click does depends on the click mode.
    map.on('click', (event) => this.onMapClick?.(event.latlng));
    this.map = map;
    return map;
  }

  // The map keeps the view the user set unless it got new things to show. It keeps it when:
  // - nothing shown changed (the redraw came from the route, the theme, or the click mode);
  // - the sequence changed by the user's click or drag, so on the part of the map they see;
  // - only the colour, label or highlighting of the areas changed, not their boundaries;
  // - only the position pin moved, because the user set it by clicking on the part of the map they see;
  // - the page asked for it with keepView.
  private keepsView(
    locations: MapLocation[],
    position: MapLocation | null,
    circle: MapCircle | null,
    areas: MapArea[],
  ): boolean {
    const previous = this.previouslyShown;
    if (previous !== null && this.keepView()) {
      return true;
    }
    if (previous === null || previous.circle !== circle) {
      return false;
    }
    const sameLocations = locations === previous.locations || locations === this.reportedLocations;
    const positionKept =
      position === previous.position || (previous.position !== null && position !== null);
    return sameLocations && positionKept && sameBoundaries(areas, previous.areas);
  }

  // The map frames all pins, the position pin, the whole circle and all areas; with nothing to show, Novi Sad.
  private frame(
    map: L.Map,
    locations: MapLocation[],
    position: MapLocation | null,
    circle: MapCircle | null,
    areas: MapArea[],
  ): void {
    const framed = [...locations, ...areas.flatMap((area) => area.boundary)].map(toLatLng);
    if (position !== null) {
      framed.push(toLatLng(position));
    }
    if (framed.length === 0 && circle === null) {
      map.setView(DEFAULT_CENTER, DEFAULT_ZOOM);
      return;
    }
    const bounds = L.latLngBounds(framed);
    if (circle !== null) {
      bounds.extend(toLatLng(circle.center).toBounds(2 * circle.radiusInMetres));
    }
    map.fitBounds(bounds, { maxZoom: MAX_FIT_ZOOM, padding: [24, 24] });
  }

  // An area with its label in the middle. Unless an area is being picked, it does not take clicks,
  // so a click inside it goes to the map.
  private addArea(area: MapArea, index: number, picking: boolean): void {
    const polygon = L.polygon(area.boundary.map(toLatLng), {
      className: area.highlighted ? 'map-area map-area--highlighted' : 'map-area',
      color: area.color,
      fillOpacity: area.highlighted ? 0.5 : 0.2,
      interactive: picking,
      pane: AREAS_PANE,
      weight: area.highlighted ? 5 : 2,
    }).addTo(this.layers);
    if (picking) {
      polygon.on('click', () => this.areaPicked.emit(index));
    }
    L.marker(polygon.getCenter(), {
      icon: areaLabelIcon(area.label),
      interactive: false,
      keyboard: false,
      pane: AREA_LABELS_PANE,
    }).addTo(this.layers);
  }

  // A pin with its number. Leaflet builds its HTML outside the template, so it is styled inline from tokens.
  private addNumberedPin(
    point: L.LatLng,
    index: number,
    editable: boolean,
    pickingArea: boolean,
  ): void {
    const icon = L.divIcon({
      className: 'map-pin',
      html:
        '<span style="display: flex; align-items: center; justify-content: center; ' +
        'width: 100%; height: 100%; border-radius: 50%; background: var(--color-accent); ' +
        'color: var(--color-accent-text); border: 2px solid var(--color-surface); ' +
        `font-size: var(--font-size-sm); font-weight: bold;">${index + 1}</span>`,
      iconSize: [28, 28],
    });
    // The title shows on hover and is read by screen readers.
    const picking = this.pickingPin();
    const title = editable
      ? `Location ${index + 1}: drag to move, click to ${picking ? 'open' : 'remove'}`
      : `Location ${index + 1}`;
    const interactive = editable || pickingArea;
    const marker = L.marker(point, { draggable: editable, icon, interactive, title });
    marker.addTo(this.layers);
    if (!editable) {
      return;
    }
    // While dragging, Leaflet moves only the pin; the sequence is reported when the user releases it.
    marker.on('dragend', () => this.moveLocation(index, marker.getLatLng()));
    marker.on('click', () => (picking ? this.pinPicked.emit(index) : this.removeLocation(index)));
  }

  // Pins without numbers, for picking a pin. The highlighted pin changes on the map itself,
  // without a redraw, so the map keeps the view the user set.
  private addPickablePins(points: L.LatLng[]): void {
    const picked = this.pickedPin;
    const pins = points.map((point, i) =>
      L.marker(point, { icon: pickablePinIcon(i === picked), title: `Location ${i + 1}` }).addTo(
        this.layers,
      ),
    );
    pins.forEach((pin, index) =>
      pin.on('click', () => {
        this.pickedPin = index;
        pins.forEach((other, i) => other.setIcon(pickablePinIcon(i === index)));
        this.pinPicked.emit(index);
      }),
    );
  }

  // The position pin is a square without a number, unlike the sequence's round pins. It does not
  // take clicks, so a click on it goes to the map, except while picking an area: then a click on
  // it does nothing.
  private addPositionPin(point: L.LatLng, pickingArea: boolean): void {
    const icon = L.divIcon({
      className: 'map-position',
      html:
        '<span style="display: block; width: 100%; height: 100%; ' +
        'background: var(--color-success); border: 3px solid var(--color-surface); ' +
        'outline: 2px solid var(--color-success);"></span>',
      iconSize: [18, 18],
    });
    L.marker(point, { icon, interactive: pickingArea, title: 'Your position' }).addTo(this.layers);
  }

  private addLocation(point: L.LatLng): void {
    const locations = this.locations();
    const maxPins = this.maxPins();
    const location = toMapLocation(point);

    if (maxPins === 1 && locations.length >= 1) {
      this.report([location]);
      return;
    }
    if (maxPins !== null && locations.length >= maxPins) {
      this.showLimitMessage();
      return;
    }
    this.report([...locations, location]);
  }

  private moveLocation(index: number, point: L.LatLng): void {
    this.report(
      this.locations().map((location, i) => (i === index ? toMapLocation(point) : location)),
    );
  }

  private removeLocation(index: number): void {
    this.report(this.locations().filter((_, i) => i !== index));
  }

  // Remembers the reported sequence, so the map keeps the view when the page passes it back.
  private report(locations: MapLocation[]): void {
    this.reportedLocations = locations;
    this.locationsChange.emit(locations);
  }

  private showLimitMessage(): void {
    this.limitReached.set(true);
    clearTimeout(this.limitMessageTimer);
    this.limitMessageTimer = setTimeout(() => this.limitReached.set(false), LIMIT_MESSAGE_MS);
  }
}

// A pin without a number. Leaflet builds its HTML outside the template, so it is styled inline
// from tokens; the highlighted pin is larger, with a thicker border in the accent colour.
function pickablePinIcon(picked: boolean): L.DivIcon {
  const size = picked ? 28 : 18;
  const border = picked ? 6 : 3;
  return L.divIcon({
    className: picked ? 'map-pin map-pin--picked' : 'map-pin',
    html:
      '<span style="display: block; box-sizing: border-box; width: 100%; height: 100%; ' +
      'border-radius: 50%; background: var(--color-surface); ' +
      `border: ${border}px solid var(--color-accent);"></span>`,
    iconSize: [size, size],
  });
}

// An area's label. The page may put a name typed by a user in it, so it is set as text, never as HTML.
function areaLabelIcon(label: string): L.DivIcon {
  const text = document.createElement('span');
  text.textContent = label;
  text.style.cssText =
    'position: absolute; transform: translate(-50%, -50%); white-space: nowrap; ' +
    'padding: var(--space-1) var(--space-2); border-radius: var(--radius); ' +
    'background: var(--color-surface); color: var(--color-text); font-size: var(--font-size-sm);';
  return L.divIcon({ className: 'map-area-label', html: text, iconSize: [0, 0] });
}

// Compares the boundaries point by point, because a page may build new arrays when only a colour changes.
function sameBoundaries(areas: MapArea[], previous: MapArea[]): boolean {
  return (
    areas.length === previous.length &&
    areas.every((area, i) => {
      const boundary = previous[i].boundary;
      return (
        area.boundary.length === boundary.length &&
        area.boundary.every(
          (point, j) =>
            point.latitude === boundary[j].latitude && point.longitude === boundary[j].longitude,
        )
      );
    })
  );
}

function toMapLocation(point: L.LatLng): MapLocation {
  return { latitude: point.lat, longitude: point.lng };
}

function toLatLng(location: MapLocation): L.LatLng {
  return L.latLng(location.latitude, location.longitude);
}

function walkingRouteUrl(locations: MapLocation[]): string {
  const query = locations
    .map(
      (location, i) =>
        `locations[${i}].latitude=${location.latitude}&locations[${i}].longitude=${location.longitude}`,
    )
    .join('&');
  return `/api/maps/walking-routes?${query}`;
}

function lengthInKilometres(points: L.LatLng[]): number {
  let metres = 0;
  for (let i = 1; i < points.length; i++) {
    metres += points[i - 1].distanceTo(points[i]);
  }
  return metres / 1000;
}
