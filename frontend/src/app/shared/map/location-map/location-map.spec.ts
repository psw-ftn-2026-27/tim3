import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import * as L from 'leaflet';
import { LocationMap, MapArea, MapCircle, MapLocation, RouteKind } from './location-map';

// One degree of longitude at the equator, measured along the Earth's surface (radius 6371 km).
const ONE_DEGREE_KM = (Math.PI * 6371) / 180;

const WALKING_ROUTES_URL = '/api/maps/walking-routes';
const MESSAGE = 'The route does not follow the streets: straight lines are shown.';
const LIMIT_MESSAGE = 'You have entered the maximum number of pins.';
const NO_POSITION_MESSAGE = 'Your position has not been set yet.';

// Two squares side by side, with a gap between them.
const WEST: MapArea = {
  boundary: square(0, 0),
  color: '#aa0000',
  label: 'West: <b>Wolves</b>',
  highlighted: false,
};
const EAST: MapArea = {
  boundary: square(0, 3),
  color: '#00aa00',
  label: 'East: free',
  highlighted: true,
};

// A square with sides of 2 degrees around the given centre.
function square(latitude: number, longitude: number): MapLocation[] {
  return [
    { latitude: latitude - 1, longitude: longitude - 1 },
    { latitude: latitude - 1, longitude: longitude + 1 },
    { latitude: latitude + 1, longitude: longitude + 1 },
    { latitude: latitude + 1, longitude: longitude - 1 },
  ];
}

describe('LocationMap', () => {
  let fixture: ComponentFixture<LocationMap>;
  let httpTesting: HttpTestingController;
  let lengths: number[];
  let notAlongStreets: number;
  let addedLines: ReturnType<typeof vi.spyOn>;
  let addedTiles: ReturnType<typeof vi.spyOn>;
  let addedPins: ReturnType<typeof vi.spyOn>;
  let changes: MapLocation[][];
  let positions: MapLocation[];
  let addedCircles: ReturnType<typeof vi.spyOn>;
  let fittedBounds: ReturnType<typeof vi.spyOn>;
  let centers: MapLocation[];
  let picks: number[];
  let areaPicks: number[];

  function show(locations: MapLocation[], route: RouteKind): void {
    fixture.componentRef.setInput('locations', locations);
    fixture.componentRef.setInput('route', route);
    fixture.detectChanges();
  }

  function count(selector: string): number {
    return fixture.nativeElement.querySelectorAll(selector).length;
  }

  // The points of the last line added to the map. jsdom does not lay out elements, so Leaflet clips
  // the SVG path to an empty view and the points cannot be read from it, only from the line itself.
  function lastRoutePoints(): L.LatLng[] {
    const lines = addedLines.mock.contexts as L.Polyline[];
    return lines[lines.length - 1].getLatLngs() as L.LatLng[];
  }

  // Choosing a sequence: the map and pins are read from Leaflet, and clicks and drags are raised
  // as events, because jsdom does not lay out elements, so nothing can be clicked at an exact spot.
  function select(locations: MapLocation[], route: RouteKind, maxPins: number | null = null): void {
    fixture.componentRef.setInput('selectable', true);
    fixture.componentRef.setInput('maxPins', maxPins);
    show(locations, route);
  }

  // Like a page: the new sequence the map reports is passed back through the input.
  function writeBack(): void {
    fixture.componentRef.setInput('locations', changes.at(-1));
    fixture.detectChanges();
  }

  function clickOnMap(location: MapLocation): void {
    const map = addedTiles.mock.calls.at(-1)![0] as L.Map;
    map.fire('click', { latlng: L.latLng(location.latitude, location.longitude) });
    fixture.detectChanges();
  }

  // Pins on the map currently shown, in the order they were added.
  function currentPins(): L.Marker[] {
    const map = addedTiles.mock.calls.at(-1)![0] as L.Map;
    return (addedPins.mock.contexts as L.Marker[]).filter((pin) => map.hasLayer(pin));
  }

  function pinNumbers(): string[] {
    return Array.from(
      fixture.nativeElement.querySelectorAll('.map-pin') as NodeListOf<HTMLElement>,
    ).map((pin) => pin.textContent!.trim());
  }

  // A map that offers setting the position, with sequence choosing and the chosen click mode.
  function offerPosition(
    locations: MapLocation[],
    settingPosition: boolean,
    position: MapLocation | null = null,
    positionMissing = false,
  ): void {
    fixture.componentRef.setInput('positionSettable', true);
    fixture.componentRef.setInput('settingPosition', settingPosition);
    fixture.componentRef.setInput('position', position);
    fixture.componentRef.setInput('positionMissing', positionMissing);
    select(locations, 'none');
  }

  // Circles on the map currently shown.
  function currentCircles(): L.Circle[] {
    const map = addedTiles.mock.calls.at(-1)![0] as L.Map;
    return (addedCircles.mock.contexts as L.Circle[]).filter((circle) => map.hasLayer(circle));
  }

  function showCircle(circle: MapCircle | null): void {
    fixture.componentRef.setInput('circle', circle);
    fixture.detectChanges();
  }

  // A map in pin picking, without sequence choosing unless the test turns it on.
  function pickPins(locations: MapLocation[], selectable = false): void {
    fixture.componentRef.setInput('pickingPin', true);
    fixture.componentRef.setInput('selectable', selectable);
    show(locations, 'none');
  }

  // Indexes of the highlighted pins on the map currently shown.
  function pickedPins(): number[] {
    return currentPins()
      .map((pin, i) => (pin.getElement()!.classList.contains('map-pin--picked') ? i : -1))
      .filter((i) => i !== -1);
  }

  function showAreas(areas: MapArea[], pickingArea = false): void {
    fixture.componentRef.setInput('areas', areas);
    fixture.componentRef.setInput('pickingArea', pickingArea);
    fixture.detectChanges();
  }

  function elements(selector: string): Element[] {
    return Array.from(fixture.nativeElement.querySelectorAll(selector));
  }

  // A real click at a location, with the elements drawn there from the top one down. jsdom does
  // not lay out elements, so the test finds the one the browser would hit: leaflet.css lets only
  // elements with the leaflet-interactive class take clicks, and any other lets the click through
  // to what is under it, in the end the map itself.
  function clickAt(location: MapLocation, ...drawnThere: Element[]): void {
    const map = addedTiles.mock.calls.at(-1)![0] as L.Map;
    const point = map.latLngToContainerPoint(L.latLng(location.latitude, location.longitude));
    const hit =
      drawnThere.find((element) => element.classList.contains('leaflet-interactive')) ??
      map.getContainer();
    hit.dispatchEvent(
      new MouseEvent('click', { bubbles: true, clientX: point.x, clientY: point.y }),
    );
    fixture.detectChanges();
  }

  function walkingRouteRequests(): number {
    return httpTesting.match((request) => request.url.startsWith(WALKING_ROUTES_URL)).length;
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    httpTesting = TestBed.inject(HttpTestingController);
    addedLines = vi.spyOn(L.Polyline.prototype, 'onAdd');
    addedTiles = vi.spyOn(L.TileLayer.prototype, 'onAdd');
    addedPins = vi.spyOn(L.Marker.prototype, 'onAdd');
    addedCircles = vi.spyOn(L.Circle.prototype, 'onAdd');
    fittedBounds = vi.spyOn(L.Map.prototype, 'fitBounds');
    fixture = TestBed.createComponent(LocationMap);
    lengths = [];
    notAlongStreets = 0;
    changes = [];
    positions = [];
    centers = [];
    picks = [];
    areaPicks = [];
    fixture.componentInstance.areaPicked.subscribe((index) => areaPicks.push(index));
    fixture.componentInstance.pinPicked.subscribe((index) => picks.push(index));
    fixture.componentInstance.circleCenterSet.subscribe((center) => centers.push(center));
    fixture.componentInstance.positionSet.subscribe((position) => positions.push(position));
    fixture.componentInstance.locationsChange.subscribe((locations) => changes.push(locations));
    fixture.componentInstance.routeLength.subscribe((length) => lengths.push(length));
    fixture.componentInstance.routeNotAlongStreets.subscribe(() => notAlongStreets++);
  });

  afterEach(() => {
    addedLines.mockRestore();
    addedTiles.mockRestore();
    addedPins.mockRestore();
    addedCircles.mockRestore();
    fittedBounds.mockRestore();
    httpTesting.verify();
  });

  it('adds up the distances between neighbouring locations in the order given', () => {
    show(
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 1 },
        { latitude: 0, longitude: 3 },
      ],
      'straight',
    );
    expect(lengths.at(-1)).toBeCloseTo(3 * ONE_DEGREE_KM, 6);

    show(
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 3 },
        { latitude: 0, longitude: 1 },
      ],
      'straight',
    );
    expect(lengths.at(-1)).toBeCloseTo(5 * ONE_DEGREE_KM, 6);
  });

  it('with one location or none gives 0 km and draws no line', () => {
    show([{ latitude: 45.25, longitude: 19.85 }], 'straight');
    expect(lengths.at(-1)).toBe(0);
    expect(count('.map-route')).toBe(0);

    show([], 'straight');
    expect(lengths.at(-1)).toBe(0);
    expect(count('.map-route')).toBe(0);
  });

  it('shows one pin per location, and the route only when asked', () => {
    const locations = [
      { latitude: 45.25, longitude: 19.84 },
      { latitude: 45.26, longitude: 19.85 },
      { latitude: 45.24, longitude: 19.86 },
    ];

    show(locations, 'none');
    expect(count('.map-pin')).toBe(3);
    expect(count('.map-route')).toBe(0);
    expect(lengths).toEqual([]);

    show(locations, 'straight');
    expect(count('.map-pin')).toBe(3);
    expect(count('.map-route')).toBe(1);
  });

  it('on new locations removes the old pins and computes the length again', () => {
    show(
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 1 },
        { latitude: 0, longitude: 2 },
      ],
      'straight',
    );
    expect(count('.map-pin')).toBe(3);
    expect(lengths.at(-1)).toBeCloseTo(2 * ONE_DEGREE_KM, 6);

    show(
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 4 },
      ],
      'straight',
    );
    expect(count('.map-pin')).toBe(2);
    expect(lengths.at(-1)).toBeCloseTo(4 * ONE_DEGREE_KM, 6);
  });

  it('without a chosen route draws no route, reports no length and sends no request', () => {
    fixture.componentRef.setInput('locations', [
      { latitude: 0, longitude: 0 },
      { latitude: 0, longitude: 1 },
    ]);
    fixture.detectChanges();
    TestBed.tick();

    expect(count('.map-pin')).toBe(2);
    expect(count('.map-route')).toBe(0);
    expect(lengths).toEqual([]);
    expect(walkingRouteRequests()).toBe(0);
  });

  it('asks the server for a route only when the street route is chosen', () => {
    const locations = [
      { latitude: 45.25, longitude: 19.84 },
      { latitude: 45.26, longitude: 19.85 },
    ];

    show(locations, 'none');
    TestBed.tick();
    expect(walkingRouteRequests()).toBe(0);

    show(locations, 'straight');
    TestBed.tick();
    expect(walkingRouteRequests()).toBe(0);

    show(locations, 'streets');
    TestBed.tick();
    httpTesting.expectOne(
      `${WALKING_ROUTES_URL}?locations[0].latitude=45.25&locations[0].longitude=19.84` +
        '&locations[1].latitude=45.26&locations[1].longitude=19.85',
    );
  });

  it('when the street route arrives, draws a line through the returned points and reports the length from the server', async () => {
    show(
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 1 },
      ],
      'streets',
    );
    TestBed.tick();
    // While waiting for the answer, only the pins are shown.
    expect(count('.map-pin')).toBe(2);
    expect(count('.map-route')).toBe(0);
    expect(lengths).toEqual([]);

    httpTesting
      .expectOne((request) => request.url.startsWith(WALKING_ROUTES_URL))
      .flush({
        points: [
          { latitude: 0, longitude: 0 },
          { latitude: 0.5, longitude: 0.5 },
          { latitude: 0, longitude: 1 },
        ],
        lengthInKilometres: 150,
      });
    await fixture.whenStable();

    expect(count('.map-route')).toBe(1);
    expect(lastRoutePoints().map((point) => [point.lat, point.lng])).toEqual([
      [0, 0],
      [0.5, 0.5],
      [0, 1],
    ]);
    expect(lengths.at(-1)).toBe(150);
    expect(notAlongStreets).toBe(0);
    expect(fixture.nativeElement.textContent).not.toContain(MESSAGE);
  });

  it('when the route request fails, draws straight lines, shows a message and reports the straight-line length', async () => {
    show(
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 1 },
        { latitude: 0, longitude: 3 },
      ],
      'streets',
    );
    TestBed.tick();

    httpTesting
      .expectOne((request) => request.url.startsWith(WALKING_ROUTES_URL))
      .flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect(count('.map-route')).toBe(1);
    expect(lengths.at(-1)).toBeCloseTo(3 * ONE_DEGREE_KM, 6);
    expect(notAlongStreets).toBe(1);
    expect(fixture.nativeElement.textContent).toContain(MESSAGE);
  });

  it('with fewer than two locations on the street route sends no request, draws no line and gives 0 km', () => {
    show([{ latitude: 45.25, longitude: 19.85 }], 'streets');
    TestBed.tick();
    expect(walkingRouteRequests()).toBe(0);
    expect(count('.map-route')).toBe(0);
    expect(lengths.at(-1)).toBe(0);

    show([], 'streets');
    TestBed.tick();
    expect(walkingRouteRequests()).toBe(0);
    expect(count('.map-route')).toBe(0);
    expect(lengths.at(-1)).toBe(0);
  });

  it('while choosing, a click on the empty map adds a location at the end and the route goes through the whole new sequence', () => {
    select(
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 1 },
      ],
      'straight',
    );

    clickOnMap({ latitude: 0, longitude: 3 });
    expect(changes).toEqual([
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 1 },
        { latitude: 0, longitude: 3 },
      ],
    ]);

    writeBack();
    expect(lastRoutePoints().map((point) => [point.lat, point.lng])).toEqual([
      [0, 0],
      [0, 1],
      [0, 3],
    ]);
    expect(lengths.at(-1)).toBeCloseTo(3 * ONE_DEGREE_KM, 6);
  });

  it('while choosing, a click on a pin in the middle removes it, and the pins after it are numbered one lower', () => {
    select(
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 1 },
        { latitude: 0, longitude: 2 },
      ],
      'straight',
    );
    expect(pinNumbers()).toEqual(['1', '2', '3']);

    currentPins()[1].fire('click');
    expect(changes).toEqual([
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 2 },
      ],
    ]);

    writeBack();
    expect(pinNumbers()).toEqual(['1', '2']);
    expect(currentPins()[1].getLatLng().lng).toBe(2);
  });

  it('while a pin is dragged reports no sequence and asks for no route, and after release changes only that pin', async () => {
    select(
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 1 },
        { latitude: 0, longitude: 2 },
      ],
      'streets',
    );
    TestBed.tick();
    httpTesting
      .expectOne((request) => request.url.startsWith(WALKING_ROUTES_URL))
      .flush({
        points: [
          { latitude: 0, longitude: 0 },
          { latitude: 0, longitude: 2 },
        ],
        lengthInKilometres: 250,
      });
    await fixture.whenStable();
    const linesBeforeDrag = addedLines.mock.calls.length;

    const pin = currentPins()[1];
    pin.fire('dragstart');
    pin.setLatLng(L.latLng(0.5, 1.5));
    pin.fire('drag');
    fixture.detectChanges();
    TestBed.tick();
    expect(changes).toEqual([]);
    expect(walkingRouteRequests()).toBe(0);
    expect(addedLines.mock.calls.length).toBe(linesBeforeDrag);

    pin.fire('dragend');
    expect(changes).toEqual([
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0.5, longitude: 1.5 },
        { latitude: 0, longitude: 2 },
      ],
    ]);
  });

  it('with a limit of 1 a click on the empty map moves the existing pin', () => {
    select([{ latitude: 0, longitude: 0 }], 'none', 1);

    clickOnMap({ latitude: 1, longitude: 1 });
    expect(changes).toEqual([[{ latitude: 1, longitude: 1 }]]);

    writeBack();
    expect(pinNumbers()).toEqual(['1']);
  });

  it('with a reached limit above 1 a click on the empty map adds no pin and shows a message', () => {
    select(
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 1 },
      ],
      'none',
      2,
    );
    expect(fixture.nativeElement.textContent).not.toContain(LIMIT_MESSAGE);

    clickOnMap({ latitude: 0, longitude: 2 });
    expect(changes).toEqual([]);
    expect(pinNumbers()).toEqual(['1', '2']);
    expect(fixture.nativeElement.textContent).toContain(LIMIT_MESSAGE);
  });

  it('shows the starting sequence as numbered pins, and a click on the empty map adds a pin after them', () => {
    const start = [
      { latitude: 45.25, longitude: 19.84 },
      { latitude: 45.26, longitude: 19.85 },
      { latitude: 45.24, longitude: 19.86 },
    ];
    select(start, 'none');
    expect(pinNumbers()).toEqual(['1', '2', '3']);

    clickOnMap({ latitude: 45.27, longitude: 19.87 });
    expect(changes).toEqual([[...start, { latitude: 45.27, longitude: 19.87 }]]);

    writeBack();
    expect(pinNumbers()).toEqual(['1', '2', '3', '4']);
  });

  it('while setting the position a click reports it and leaves the sequence, and while choosing a sequence it does not', () => {
    const start = [
      { latitude: 0, longitude: 0 },
      { latitude: 0, longitude: 1 },
    ];

    offerPosition(start, true);
    clickOnMap({ latitude: 1, longitude: 1 });
    currentPins()[1].fire('click');
    currentPins()[0].fire('dragend');
    expect(positions).toEqual([{ latitude: 1, longitude: 1 }]);
    expect(changes).toEqual([]);
    expect(pinNumbers()).toEqual(['1', '2']);

    offerPosition(start, false);
    clickOnMap({ latitude: 2, longitude: 2 });
    expect(changes).toEqual([[...start, { latitude: 2, longitude: 2 }]]);
    expect(positions).toEqual([{ latitude: 1, longitude: 1 }]);
  });

  it('without a position shows a message, and with one a pin unlike the pins of the sequence', () => {
    const start = [
      { latitude: 0, longitude: 0 },
      { latitude: 0, longitude: 1 },
    ];

    offerPosition(start, false, null, true);
    expect(fixture.nativeElement.textContent).toContain(NO_POSITION_MESSAGE);
    expect(count('.map-position')).toBe(0);

    offerPosition(start, false);
    expect(fixture.nativeElement.textContent).not.toContain(NO_POSITION_MESSAGE);
    expect(count('.map-position')).toBe(0);

    offerPosition(start, false, { latitude: 1, longitude: 1 });
    expect(fixture.nativeElement.textContent).not.toContain(NO_POSITION_MESSAGE);
    expect(count('.map-position')).toBe(1);
    expect(count('.map-position.map-pin')).toBe(0);
    expect(pinNumbers()).toEqual(['1', '2']);
  });
  it('when only the position pin moves, keeps the view the user set, and frames a new sequence again', () => {
    const start = [
      { latitude: 0, longitude: 0 },
      { latitude: 0, longitude: 1 },
    ];
    offerPosition(start, true, { latitude: 1, longitude: 1 });
    const firstMap = addedTiles.mock.calls.at(-1)![0] as L.Map;
    firstMap.setView(L.latLng(0.5, 0.5), 7);

    fixture.componentRef.setInput('position', { latitude: 0.6, longitude: 0.6 });
    fixture.detectChanges();
    // The map is made once, so its tiles are added once and the same map is redrawn.
    expect(addedTiles.mock.calls.length).toBe(1);
    expect(firstMap.getZoom()).toBe(7);
    expect(firstMap.getCenter()).toEqual(L.latLng(0.5, 0.5));

    fixture.componentRef.setInput('locations', [...start, { latitude: 0, longitude: 2 }]);
    fixture.detectChanges();
    expect(firstMap.getZoom()).not.toBe(7);
  });

  it('with a centre and radius draws one circle with the radius in metres, and a new radius around the same centre', () => {
    show([{ latitude: 45.25, longitude: 19.84 }], 'none');
    showCircle({ center: { latitude: 45.26, longitude: 19.85 }, radiusInMetres: 500 });
    expect(currentCircles().length).toBe(1);
    expect(currentCircles()[0].getLatLng()).toEqual(L.latLng(45.26, 19.85));
    expect(currentCircles()[0].getRadius()).toBe(500);

    showCircle({ center: { latitude: 45.26, longitude: 19.85 }, radiusInMetres: 800 });
    expect(currentCircles().length).toBe(1);
    expect(currentCircles()[0].getLatLng()).toEqual(L.latLng(45.26, 19.85));
    expect(currentCircles()[0].getRadius()).toBe(800);
  });

  it('without a centre draws no circle, and when the page removes the centre the circle disappears', () => {
    show([{ latitude: 45.25, longitude: 19.84 }], 'none');
    expect(currentCircles().length).toBe(0);

    showCircle({ center: { latitude: 45.26, longitude: 19.85 }, radiusInMetres: 500 });
    expect(currentCircles().length).toBe(1);

    showCircle(null);
    expect(currentCircles().length).toBe(0);
  });

  it('frames the whole circle and all pins', () => {
    const locations = [
      { latitude: 0, longitude: 0 },
      { latitude: 0, longitude: 0.1 },
    ];
    show(locations, 'none');
    showCircle({ center: { latitude: 0, longitude: 2 }, radiusInMetres: 50000 });

    const framed = fittedBounds.mock.calls.at(-1)![0] as L.LatLngBounds;
    expect(framed.contains(L.latLng(0, 2).toBounds(100000))).toBe(true);
    for (const location of locations) {
      expect(framed.contains(L.latLng(location.latitude, location.longitude))).toBe(true);
    }
  });

  it('while picking a circle a click on the empty map reports the centre, each next one a new centre, without reporting a sequence or position', () => {
    const start = [
      { latitude: 0, longitude: 0 },
      { latitude: 0, longitude: 1 },
    ];
    fixture.componentRef.setInput('pickingCircle', true);
    offerPosition(start, false);

    clickOnMap({ latitude: 1, longitude: 1 });
    clickOnMap({ latitude: 2, longitude: 2 });
    currentPins()[1].fire('click');
    currentPins()[0].fire('dragend');
    expect(centers).toEqual([
      { latitude: 1, longitude: 1 },
      { latitude: 2, longitude: 2 },
    ]);
    expect(changes).toEqual([]);
    expect(positions).toEqual([]);
    expect(pinNumbers()).toEqual(['1', '2']);
  });

  it('when circle picking is off or setting the position is on, a click reports no centre', () => {
    const start = [{ latitude: 0, longitude: 0 }];

    offerPosition(start, false);
    clickOnMap({ latitude: 1, longitude: 1 });
    expect(centers).toEqual([]);

    fixture.componentRef.setInput('pickingCircle', true);
    offerPosition(start, true);
    clickOnMap({ latitude: 2, longitude: 2 });
    expect(centers).toEqual([]);
    expect(positions).toEqual([{ latitude: 2, longitude: 2 }]);
  });

  it('without pin picking a click on a pin does not highlight it or report an index', () => {
    show(
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 1 },
      ],
      'none',
    );
    const map = addedTiles.mock.calls.at(-1)![0] as L.Map;
    const pins: L.CircleMarker[] = [];
    map.eachLayer((layer) => {
      if (layer instanceof L.CircleMarker) {
        pins.push(layer);
      }
    });
    expect(pins.length).toBe(2);

    pins[1].fire('click', { latlng: pins[1].getLatLng() });
    fixture.detectChanges();
    expect(picks).toEqual([]);
    expect(count('.map-pin--picked')).toBe(0);
  });

  it('while picking a pin a click on a pin highlights it and reports its index, reports no sequence, and the pin stays', () => {
    pickPins([
      { latitude: 0, longitude: 0 },
      { latitude: 0, longitude: 1 },
      { latitude: 0, longitude: 2 },
    ]);
    expect(pickedPins()).toEqual([]);
    expect(pinNumbers()).toEqual(['', '', '']);

    currentPins()[1].fire('click');
    fixture.detectChanges();
    expect(picks).toEqual([1]);
    expect(pickedPins()).toEqual([1]);
    expect(changes).toEqual([]);
    expect(currentPins().map((pin) => pin.getLatLng().lng)).toEqual([0, 1, 2]);
  });

  it('while picking a pin a click on another pin highlights only that one and reports the new index', () => {
    pickPins([
      { latitude: 0, longitude: 0 },
      { latitude: 0, longitude: 1 },
      { latitude: 0, longitude: 2 },
    ]);

    currentPins()[0].fire('click');
    currentPins()[2].fire('click');
    fixture.detectChanges();
    expect(picks).toEqual([0, 2]);
    expect(pickedPins()).toEqual([2]);
  });

  it('while picking a pin a click on the empty map keeps the highlighted pin and reports nothing', () => {
    pickPins([
      { latitude: 0, longitude: 0 },
      { latitude: 0, longitude: 1 },
    ]);
    currentPins()[1].fire('click');
    fixture.detectChanges();

    clickOnMap({ latitude: 1, longitude: 1 });
    expect(picks).toEqual([1]);
    expect(pickedPins()).toEqual([1]);
    expect(changes).toEqual([]);
    expect(centers).toEqual([]);
    expect(positions).toEqual([]);
  });

  it('when the page passes new locations, no pin is highlighted', () => {
    pickPins([
      { latitude: 0, longitude: 0 },
      { latitude: 0, longitude: 1 },
    ]);
    currentPins()[1].fire('click');
    fixture.detectChanges();
    expect(pickedPins()).toEqual([1]);

    fixture.componentRef.setInput('locations', [
      { latitude: 1, longitude: 0 },
      { latitude: 1, longitude: 1 },
    ]);
    fixture.detectChanges();
    expect(currentPins().length).toBe(2);
    expect(pickedPins()).toEqual([]);
    expect(count('.map-pin--picked')).toBe(0);
  });

  it('with both sequence choosing and pin picking a click on a pin reports its index and keeps the pin', () => {
    pickPins(
      [
        { latitude: 0, longitude: 0 },
        { latitude: 0, longitude: 1 },
      ],
      true,
    );
    expect(pinNumbers()).toEqual(['1', '2']);

    currentPins()[0].fire('click');
    fixture.detectChanges();
    expect(changes).toEqual([]);
    expect(picks).toEqual([0]);
    expect(pinNumbers()).toEqual(['1', '2']);
  });

  it('draws every area in its colour with its label and highlighting, and when the page changes them shows the new state and keeps the view', () => {
    showAreas([WEST, EAST]);
    expect(elements('.map-area').map((area) => area.getAttribute('stroke'))).toEqual([
      '#aa0000',
      '#00aa00',
    ]);
    expect(elements('.map-area').map((area) => area.getAttribute('fill'))).toEqual([
      '#aa0000',
      '#00aa00',
    ]);
    // The label is text, so HTML in a name typed by a user is shown and not run.
    expect(elements('.map-area-label').map((label) => label.textContent)).toEqual([
      'West: <b>Wolves</b>',
      'East: free',
    ]);
    const borders = elements('.map-area').map((area) => Number(area.getAttribute('stroke-width')));
    expect(borders[1]).toBeGreaterThan(borders[0]);
    const map = addedTiles.mock.calls.at(-1)![0] as L.Map;
    const framed = fittedBounds.mock.calls.at(-1)![0] as L.LatLngBounds;
    for (const corner of [...WEST.boundary, ...EAST.boundary]) {
      expect(framed.contains(L.latLng(corner.latitude, corner.longitude))).toBe(true);
    }

    map.setView(L.latLng(0.5, 0.5), 7);
    // New arrays with the same corners, as a page that builds its areas again passes them.
    showAreas([
      { ...WEST, boundary: square(0, 0), highlighted: true },
      {
        boundary: square(0, 3),
        color: '#0000aa',
        label: 'East: Foxes',
        highlighted: false,
      },
    ]);
    expect(elements('.map-area').map((area) => area.getAttribute('stroke'))).toEqual([
      '#aa0000',
      '#0000aa',
    ]);
    expect(elements('.map-area-label').map((label) => label.textContent)).toEqual([
      'West: <b>Wolves</b>',
      'East: Foxes',
    ]);
    const newBorders = elements('.map-area').map((area) =>
      Number(area.getAttribute('stroke-width')),
    );
    expect(newBorders).toEqual([borders[1], borders[0]]);
    expect(map.getZoom()).toBe(7);
    expect(map.getCenter()).toEqual(L.latLng(0.5, 0.5));
  });

  it('while picking an area a click on an area reports only its index and adds no pin', () => {
    select([], 'none');
    showAreas([WEST, EAST], true);

    clickAt({ latitude: 0, longitude: 3 }, elements('.map-area')[1]);
    expect(areaPicks).toEqual([1]);

    // Outside all areas a click picks nothing.
    clickAt({ latitude: 5, longitude: 5 });
    expect(areaPicks).toEqual([1]);
    expect(changes).toEqual([]);
    expect(picks).toEqual([]);
    expect(centers).toEqual([]);
    expect(positions).toEqual([]);
  });

  it('without area picking a click inside an area adds a pin as on the empty map and reports no area', () => {
    select([], 'none');
    showAreas([WEST, EAST]);

    clickAt({ latitude: 0, longitude: 3 }, elements('.map-area')[1]);
    expect(areaPicks).toEqual([]);
    expect(changes.length).toBe(1);
    expect(changes[0].length).toBe(1);
    // The place is read from whole pixels, so it is only close to the clicked one.
    expect(changes[0][0].latitude).toBeCloseTo(0, 1);
    expect(changes[0][0].longitude).toBeCloseTo(3, 1);
  });

  it('draws a pin inside an area above it, and a click on the pin does not pick the area', () => {
    const inside = { latitude: 0, longitude: 0 };
    // The lowest layer that holds pins, as leaflet.css sets it; jsdom does not load that file.
    const overlayPaneZIndex = 400;
    fixture.componentRef.setInput('position', inside);
    showAreas([WEST, EAST], true);

    // Pins are drawn differently when they are only shown, picked, or chosen as a sequence.
    for (const [selectable, pickingPin] of [
      [false, false],
      [false, true],
      [true, false],
    ]) {
      fixture.componentRef.setInput('selectable', selectable);
      fixture.componentRef.setInput('pickingPin', pickingPin);
      show([inside], 'none');

      const area = elements('.map-area')[0];
      for (const drawn of [area, elements('.map-area-label')[0]]) {
        const pane = drawn.closest<HTMLElement>('.leaflet-pane')!;
        expect(Number(pane.style.zIndex)).toBeGreaterThan(0);
        expect(Number(pane.style.zIndex)).toBeLessThan(overlayPaneZIndex);
      }
      for (const pin of [elements('.map-pin')[0], elements('.map-position')[0]]) {
        expect(pin.closest('.leaflet-overlay-pane, .leaflet-marker-pane')).not.toBeNull();
        clickAt(inside, pin, area);
      }
    }
    expect(areaPicks).toEqual([]);
    expect(changes).toEqual([]);

    // The same place without a pin on top does pick the area.
    clickAt(inside, elements('.map-area')[0]);
    expect(areaPicks).toEqual([0]);
  });
});
