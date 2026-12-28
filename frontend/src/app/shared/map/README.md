# Map with locations

The `LocationMap` component (`app-location-map`) is the platform's shared display component. It shows a map with one pin on every location it is given, optionally a route between them (straight lines or along the streets), and reports the route's length. Optionally it also shows a circle around a given centre, and areas with their own colours and labels. Optionally the user chooses a sequence of locations on it, the circle's centre, one of the pins shown, or one of the areas shown. Modules use it on their pages but do not change it. The platform page `/map` (`core/map/`) is an example of its use.

## Inputs and outputs

- `locations: MapLocation[]` is the list of locations, and `MapLocation` is `{ latitude: number; longitude: number }`. The type is imported from `location-map.ts`. The component does not know module entities, so the page turns its own data (challenges, key points) into locations.
- `route: RouteKind` (default `'none'`) chooses how the route is shown. `RouteKind` is `'none' | 'straight' | 'streets'` and is imported from `location-map.ts`:
  - `'none'`: pins only, no route and no length;
  - `'straight'`: the route joins neighbouring locations with straight lines, in the order given;
  - `'streets'`: the route follows walkable streets and paths between neighbouring locations, in the order given.
- `routeLength` is an output with the drawn route's length in kilometres, as a number. It is reported every time the route is drawn, including after every change of locations. For straight lines it is the straight-line length, and for the street route the length along the streets that the server returns. With fewer than two locations no line is drawn and the length is 0, for both straight lines and the street route. Without a route (`'none'`) no length is reported.
- `routeNotAlongStreets` is an output without a value. It is reported when the street route is chosen but cannot be obtained (see below).
- `selectable: boolean` (default `false`) turns on choosing a sequence of locations (see below). Without it the map only shows locations.
- `maxPins: number | null` (default `null`, no limit) is the largest number of pins in the sequence.
- `locationsChange` is an output with the whole new sequence of locations (`MapLocation[]`), in order. It is reported only while choosing a sequence.
- `positionSettable: boolean` (default `false`) offers setting the user's position (see below). Without it the map does not offer setting the position.
- `settingPosition: boolean` (default `false`) is a click mode: while it is on, a click on the map sets the position instead of changing the sequence. It applies only together with `positionSettable`.
- `position: MapLocation | null` (default `null`) is the user's saved position, shown with its own pin. The pin is shown even without `positionSettable`, so a map that only shows the position (for example for E22 and G22) passes only this input.
- `positionMissing: boolean` (default `false`) is true when the server says the user has not set a position yet. With `positionSettable` the map then shows a message that the position has not been set.
- `positionSet` is an output with the clicked place (`MapLocation`) in the position-setting mode.
- `circle: MapCircle | null` (default `null`, no circle) is the circle the map draws (see below). `MapCircle` is `{ center: MapLocation; radiusInMetres: number }` and is imported from `location-map.ts`.
- `pickingCircle: boolean` (default `false`) is a click mode: while it is on, a click on the map chooses the circle's centre instead of changing the sequence.
- `circleCenterSet` is an output with the clicked place (`MapLocation`) while picking a circle.
- `pickingPin: boolean` (default `false`) turns on picking a pin (see below): a click on a pin highlights it.
- `pinPicked` is an output with the index (`number`) of the picked location in the `locations` array the page passed. It is reported only while picking a pin.
- `areas: MapArea[]` (default `[]`, no areas) are the areas the map draws (see below). `MapArea` is `{ boundary: MapLocation[]; color: string; label: string; highlighted: boolean }` and is imported from `location-map.ts`.
- `pickingArea: boolean` (default `false`) is a click mode: while it is on, a click on an area picks it instead of changing the sequence.
- `areaPicked` is an output with the index (`number`) of the picked area in the `areas` array the page passed. It is reported only while picking an area.
- `keepView: boolean` (default `false`) keeps the view the user set whatever the page passes (see below).

## Look and view

The basemap is OpenStreetMap, with the attribution in the map's corner; it needs no account or key. A colour filter on the tiles follows the site's theme: soft greys in the light theme and an inverted dark map in the dark theme, switched as soon as the user changes the theme. The route and circle are drawn in the accent colour, which stands out on both. Areas are drawn in the colours the page gives them, under the pins, the route and the circle.

When the map gets new things to show, it frames all pins, the position pin, the whole circle and all areas. With nothing to show it shows Novi Sad. Otherwise the map keeps the view (panning and zoom) the user set:

- when the map is redrawn without new things to show (the route arrived from the server, the route kind, click mode or theme changed);
- when the sequence changed by the user's click or drag on the map, because the user did it on the part of the map they see;
- when only the colour, label or highlighting of the areas changed, and their boundaries stayed the same;
- when only the position pin moved that was already on the map, because the user set it by clicking on the part of the map they see;
- while the page has `[keepView]="true"`. A page turns it on while the user draws and the page passes back something other than the reported sequence: a corrected sequence, a sequence without its last location, or areas that follow the drawing. The first drawing still frames everything. The `/admin/map` page (`core/neighbourhoods/`) is an example.

As soon as there is something to show, a "Show all" button in the top right corner frames everything again.

The map's height grows with the window, from 18rem to 32rem. Hovering over a pin shows its title ("Location 2", or for the position pin "Your position"), which screen readers also read; while choosing a sequence the title also says that the pin can be dragged and removed by a click.

Messages on the map are neutral when they only inform ("Finding a route along the streets…", "Your position has not been set yet.") and in the warning colour when something did not go as the user expected (the route is not along the streets, the maximum number of pins).

## Showing without a route

```ts
import { LocationMap, MapLocation } from '../../../../shared/map/location-map/location-map';

// in the page component, with imports: [LocationMap]
protected readonly locations = computed<MapLocation[]>(() =>
  (this.keyPoints.value() ?? []).map((point) => ({ latitude: point.latitude, longitude: point.longitude })),
);
```

```html
<app-location-map [locations]="locations()" />
```

## Straight lines and reading the length

```ts
protected readonly routeLength = signal(0);
```

```html
<app-location-map
  [locations]="locations()"
  [route]="'straight'"
  (routeLength)="routeLength.set($event)"
/>
<p>Route length: {{ routeLength().toFixed(2) }} km</p>
```

The page decides what to do with the length: show it, send it to its server, or ignore it.

## Route along the streets

```html
<app-location-map
  [locations]="locations()"
  [route]="'streets'"
  (routeLength)="routeLength.set($event)"
  (routeNotAlongStreets)="notAlongStreets.set(true)"
/>
```

The component itself asks the server for a walking route (`GET /api/maps/walking-routes`, the Maps module), only while the street route is chosen and there are at least two locations. While it waits for the answer, it shows only the pins with the message "Finding a route along the streets…" and reports no length. When the answer arrives, it draws a line through the points the server returned and reports the length along the streets.

The same holds when the page changes the locations or the route kind: while it waits for a new answer the component reports nothing, so the page would keep showing the previous route's length below a map without a line. That is why the page clears its length every time it changes the locations or the route kind, for example `routeLength.set(null)` with a signal of type `number | null`, and shows it only when it is not `null`. The `/map` page works this way.

When the server finds no route, does not answer, or refuses the request (for example when the user is not logged in), the component:

- draws the whole route with straight lines, never part of it along the streets;
- shows the message "The route does not follow the streets: straight lines are shown." on the map itself;
- reports the straight-line length through `routeLength`;
- reports `routeNotAlongStreets`.

The page does not have to handle `routeNotAlongStreets`, because the map already shows the message. The output is there for a page that wants to do something more, for example not send its server a length that is not along the streets. Whether the end user sees the street route at all, and when, is decided by the module on its page.

## Choosing a sequence of locations

With `[selectable]="true"` the user chooses a sequence of locations on the map:

- a click on the empty map adds a pin at the end of the sequence;
- every pin shows its number in the sequence, starting from 1;
- a pin is dragged to a new place, and the other pins stay where they are;
- a click on a pin removes it; its neighbours are joined directly, and the pins after it are numbered one lower.

The route joins the pins in sequence order, in the kind chosen by `route`, by the same rules as above. While a pin is dragged the route does not change, `locationsChange` is not reported, and no street route is requested; all of that happens only when the user releases the pin.

The component does not keep the sequence. After every add, remove, and release of a dragged pin it reports the whole new sequence through `locationsChange`, and the page must write it into its signal and pass it back to the map through `locations`. If the page does not, the map keeps showing the old sequence. The page passes the starting sequence (for example the locations of the entity being edited) through the same input. When the page passes back exactly the array the map reported, the map keeps the user's view; any other array is new things to show, so the map frames them.

```ts
protected readonly locations = signal<MapLocation[]>([]);
```

```html
<app-location-map
  [locations]="locations()"
  [route]="'straight'"
  [selectable]="true"
  (locationsChange)="locations.set($event)"
/>
```

The limit on the number of pins is set with the `maxPins` input:

- with a limit of 1, when a pin already exists, a click on the empty map moves that pin;
- with a limit above 1, once it is reached, a click on the empty map adds no pin, and the message "You have entered the maximum number of pins." briefly appears in the middle of the map.

Saving the sequence is the page's job, as is checking the smallest required number of locations (for example for a tour) on save. Whether the sequence may change is decided by the module: if it may not, the page does not turn on `selectable`. The `/map` page is an example of choosing with all three limits.

## Setting the position

Features that depend on the user being on the spot ask for their current position. Until the position comes from a phone, the user sets it by clicking on the map. Whether the map offers setting the position is decided by the page; the platform page `/map` is an example.

The map always shows the saved position from the `position` input as a green square without a number, unlike the location pins; the position pin is not dragged and not removed by a click. A click on it goes to the map, except while picking an area, when it does nothing. With `[positionSettable]="true"` the map also:

- when `positionMissing` is true, shows the message "Your position has not been set yet." on the map;
- while `settingPosition` is on, reports the clicked place through `positionSet`, and the sequence's pins are not added, moved or removed;
- while `settingPosition` is off, a click works as it does without position setting.

The component does not keep the position. The page sends the clicked place to the server (`PUT /api/maps/user-positions/me`, the Maps module), and when the server saves it, reads the position again (`GET /api/maps/user-positions/me`) and passes it back to the map through `position`. The server returns 404 until the user has set a position; only then does the page pass `positionMissing` as true. While the position is loading, or when reading it fails for another reason (for example 401 or 500), the page passes `position` as `null` and `positionMissing` as false, so the map draws no pin and shows no message. The pin therefore appears or moves only when the server saves the position, and coming back to the page shows the same position.

```html
<app-location-map
  [locations]="locations()"
  [selectable]="true"
  [positionSettable]="true"
  [settingPosition]="settingPosition()"
  [position]="position()"
  [positionMissing]="positionMissing()"
  (locationsChange)="locations.set($event)"
  (positionSet)="setPosition($event)"
/>
```

The page chooses the click mode, on `/map` with the buttons "Choose sequence", "Set position", "Choose circle", "Pick a pin" and "Pick an area".

## Circle and choosing its centre

A circle shows an area, for example the tour search area (E23) or the area for finding a hidden location (G21). The map draws it only when the page passes `circle`, with a centre and a radius in metres. The circle covers the points whose distance from the centre, measured along the Earth's surface, is not greater than the radius. It is drawn in the accent colour, like the route, and does not take clicks, so a click inside the circle goes to the map, or to the area under it while picking an area.

The page sets the radius, and the component draws what it gets. When the page changes the radius, the circle is drawn again around the same centre. The page shows the radius in whatever unit suits it (for example km), but passes it to the map in metres. The page checks the radius is valid; until it is, the page passes `circle` as `null`.

With `[pickingCircle]="true"` a click on the empty map reports the clicked place through `circleCenterSet`, and the sequence's pins are not added, moved or removed. While setting the position is on (`positionSettable` and `settingPosition`), it wins, so a click reports the position, not the centre. There is at most one centre: each next click reports a new centre, and the page writes it into its signal in place of the old one.

The component does not keep the centre. The page writes it into its signal and passes it back to the map through `circle`; if it does not, the map draws no circle. To remove the circle, the page clears its centre and passes `null`.

```ts
protected readonly circleCenter = signal<MapLocation | null>(null);
protected readonly circle = computed<MapCircle | null>(() => {
  const center = this.circleCenter();
  return center === null ? null : { center, radiusInMetres: this.radius() };
});
```

```html
<app-location-map
  [locations]="locations()"
  [pickingCircle]="true"
  [circle]="circle()"
  (circleCenterSet)="circleCenter.set($event)"
/>
```

The map does not report which points or entities are inside the circle, because it does not know module entities; the module's server decides that (for example Exploration in the location-based tour search). On the `/map` page the click mode is chosen with the buttons "Choose sequence", "Set position", "Choose circle", "Pick a pin" and "Pick an area", so exactly one is always on; the radius is set in the "Radius (m)" field, and the circle is removed with the "Remove circle" button.

## Picking a pin

Picking a pin lets the user choose one of the entities shown by clicking its pin, for example a challenge in G22 or a tour in E23. With `[pickingPin]="true"`:

- pins are shown without numbers;
- a click on a pin highlights it (it is larger, with a thicker border in the accent colour) and reports that location's index through `pinPicked`; only the last picked pin is highlighted;
- a click on a pin does not change the locations or remove the pin, so `locationsChange` is not reported;
- a click on the empty map does not change the highlighted pin and reports nothing;
- when the page passes new locations (a new array in `locations`, for example after a new search), no pin is highlighted.

When several entities share a location, their pins are not separated, and the pin on top is the one picked.

The component holds the highlighted pin. The page holds the picked entity: the map reports the index in the array the page passed, not the coordinates, because the index is unambiguous even when two entities share a location. The page builds the locations from its entities in the same order, so it finds the entity through the index. The component does not know the entities; what the page shows after a pick (challenge details, activation) is decided by the module. The map clears the highlighted pin as soon as it gets a new array, so the page clears its picked index everywhere it loads new locations (a new search, reloading the resource); otherwise the index would point to another entity in the new list. The highlighted pin is not cleared when the page passes the same array, so a page that clears its index also passes a new array (for example a copy, `[...LOCATIONS]`).

```ts
protected readonly challenges = computed(() => this.challengesResource.value() ?? []);
protected readonly locations = computed<MapLocation[]>(() =>
  this.challenges().map((challenge) => ({ latitude: challenge.latitude, longitude: challenge.longitude })),
);
protected readonly pickedIndex = signal<number | null>(null);
protected readonly pickedChallenge = computed(() => {
  const index = this.pickedIndex();
  return index === null ? null : this.challenges()[index];
});

// A new search brings a new list, so the old index no longer holds.
protected search(): void {
  this.pickedIndex.set(null);
  this.challengesResource.reload();
}
```

```html
<app-location-map
  [locations]="locations()"
  [pickingPin]="true"
  (pinPicked)="pickedIndex.set($event)"
/>
```

Picking a pin can be turned on together with choosing a sequence (`selectable` and `pickingPin`), as the tour editor does: pins stay numbered and draggable, a click on the empty map adds a pin, and a click on a pin reports its index instead of removing it. Setting the position wins: while it is on (`positionSettable` and `settingPosition`), a click on a pin reports no index. Picking a pin and picking a circle can go together, as E23 uses them: a click on the empty map reports the circle's centre, and a click on a pin reports the index and no centre. How it goes together with picking an area is described below.

On the `/map` page pin picking is turned on with the "Pick a pin" button; below the map it shows the picked location or "No pin picked.", and the "Other locations" button stands in for a new search.

## Areas and picking an area

Areas show parts of the map and their state, for example which neighbourhoods are free and which are conquered. The map draws every area in `areas`, and for each one the page sets:

- `boundary`, the corners in order, at least three; the map joins the last one with the first;
- `color`, any CSS colour, best a token (for example `'var(--color-success)'`), so it fits both themes;
- `label`, the text in the middle of the area, always shown as plain text, never as HTML;
- `highlighted`, whether the area stands out from the others with a thicker border and a stronger fill.

The map does not know teams, clubs, conquering or saved neighbourhoods: the page decides what a colour and a label mean. Areas are expected not to overlap, and the map does not check it. To show a new state, the page passes a new array; while the boundaries stay the same, the map keeps the user's view.

Without `pickingArea` areas do not take clicks, so a click inside an area works as on the empty map, for example it adds a pin while choosing a sequence. With `[pickingArea]="true"`:

- a click on an area reports its index through `areaPicked`, one area per click;
- a click outside all areas does nothing;
- a click on a pin does not pick the area under it;
- the sequence's pins are not added, moved or removed, so `locationsChange` is not reported.

Setting the position (`positionSettable` and `settingPosition`) and picking a circle (`pickingCircle`) win: while one of them is on, a click reports the position or the centre, and no area. Picking a pin can go together with picking an area when `selectable` is off: a click on a pin reports the pin's index, and a click on an area the area's index.

The component does not keep the picked area and does not highlight it by itself. The page builds the areas from its entities in the same order, finds the entity through the index, and highlights the area through `highlighted` if it wants to. When the page loads other areas, it clears its picked index, because the index would point to another entity in the new list.

```ts
protected readonly pickedAreaIndex = signal<number | null>(null);
protected readonly areas = computed<MapArea[]>(() =>
  this.neighbourhoods().map((neighbourhood, i) => ({
    boundary: neighbourhood.boundary,
    color: neighbourhood.team?.color ?? 'var(--color-text-muted)',
    label: `${neighbourhood.name}: ${neighbourhood.team?.name ?? 'free'}`,
    highlighted: i === this.pickedAreaIndex(),
  })),
);
```

```html
<app-location-map
  [areas]="areas()"
  [pickingArea]="true"
  (areaPicked)="pickedAreaIndex.set($event)"
/>
```

The `/map` page shows a few Novi Sad neighbourhoods, free ones in grey and conquered ones in the colours of made-up teams. Area picking is turned on with the "Pick an area" button; below the map it shows the picked neighbourhood or "No area picked.", and the "Conquer" button changes the colour and label of the picked one, only on the page.

## Reading the position from a module

A module never reads the position through the position endpoints, because they serve only the page where the position is set. The module's server reads it through the `IMapsApi` contract from `Maps.Contracts` (see `backend/Modules/Maps/README.md`), which returns the latitude, longitude and time it was set, or an answer that there is no position. Whether the user is near something is decided by the module, not the map.

## Which map capability each feature uses

| Feature | Map capability |
|---|---|
| E21, tour key points | Choosing a sequence of locations (`selectable`), where each key point is one pin; the route between points (`route`) and its length from the `routeLength` output. |
| E22, taking a tour | The user's position (`positionSettable`, `position`) and the route from the position to the next key point: the page passes the position and the point as two locations in `locations` and chooses `route`. The check every 10 seconds is done by the page, and the proximity rule by the module's server through `IMapsApi`. |
| E23, tour search | Showing tour pins (`locations`) and the search area circle (`circle`), whose centre the user picks by clicking (`pickingCircle`, `circleCenterSet`). Which tours are in the circle is decided by Exploration's server. Picking a tour by clicking its pin (`pickingPin`, `pinPicked`), together with circle picking on the same map. |
| G21, hidden location | The user's position (`positionSettable`, `position`); proximity is checked by the module's server through `IMapsApi`. The search area circle (`circle`), whose radius Games sets. |
| G22, challenge on the map | The user's position (`positionSettable`, `position`) and showing the challenge pins (`locations`). The check every 10 seconds is done by the page. Picking a challenge by clicking its pin (`pickingPin`, `pinPicked`). |

## Rules

- Use the map only through the inputs and outputs described above. Do not access Leaflet from a module and do not add it to a module; a new map capability is a request to the platform team.
- The page passes the locations to the component and reads them with its own `httpResource`. The only thing the component reads from the server itself is the street route, through its own `httpResource`. This is a deliberately approved exception to the rule that a resource lives only in the page: that way the whole failure handling (straight lines, message, straight-line length, output) is in one place, and modules use only the inputs and outputs. The exception holds only for platform components in `shared/`; in modules a resource still lives only in the page.
- The component draws through the Leaflet library outside the component tree, so it uses `effect()` and access to its element (`inject(ElementRef)`). The Leaflet map is made once and removed with the component (`inject(DestroyRef)`); every drawing replaces only the pins, route, circle and areas, so the tiles are not loaded again and the map does not flicker. This is an approved exception to the Angular subset, only for this component; do not copy it into modules. Leaflet builds the HTML of numbered pins, of pins in pin picking and of area labels outside the template, so the component's styles do not reach it and they are styled inline with token values (`var(--color-accent)` and the like).
- To pick light or dark tiles, the component injects the `Theme` service from `core/theme/` and reads its `dark` signal. This is the only import from `core/` into `shared/` and is likewise an approved exception for this component only; presentational components in modules still inject nothing.
