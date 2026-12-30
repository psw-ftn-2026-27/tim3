# Frontend

Mandatory patterns for `frontend/`. The root `AGENTS.md` holds the project context and
the rules that apply to both tiers; this file adds the frontend-specific ones. If a
pattern you are about to write is not described here, stop and ask.

The guiding constraint: students are frontend novices who know HTML, CSS, JavaScript
and the basics of React, and nothing about Angular. Favour code they can read over code
that is clever. Do not mirror the backend layering — there are no invariants to protect
and no persistence to abstract. The architecture is three rules inside a module
(use-case groups, pages and presentational components, queries in the page and commands
in the group's service) plus one rule between modules: they never import from each
other. Nothing more.

## Shape

Single `ng new` workspace on the current Angular major (v22 at the time of writing).
One application. No Nx, no libraries, no `NgModule`, no component library. Standalone
components only, zoneless, `OnPush` by default (both are the `ng new` defaults; do not
opt out of either).

```
frontend/src/
  environments/              build-time settings, see Conventions             [platform]
  styles.scss                @use of the four partials below, nothing else   [platform]
  styles/
    _tokens.scss             colours, spacing, radius, type as CSS custom properties
    _base.scss               reset, body, headings, links
    _layout.scss             page container, stack, grid, page head helpers
    _components.scss         global classes: button, badge, card, form field, table,
                             choices (radio buttons in place of a short select),
                             section-tabs, avatar,
                             page states (loading, empty-state, empty, error,
                             success), meta
  app/
    core/                    header (main links, XP, wallet, cart, account menu,
                             the pages of the open module), module-data.ts (what
                             the header and home read from modules),
                             auth (state, interceptor, login, register), home,
                             theme (light/dark toggle), consent (analytics
                             cookie choice), not-found (every address no route
                             matches), app.routes.ts                          [platform]
    shared/
      analytics/             sends to Google Analytics with consent: page views and
                             events from modules; analytics-events.ts is the one
                             file under shared/ a module team may edit, in its own
                             PR, with platform review (see its README)        [platform]
      cart/                  the cart outside Payment: the Cart service and the
                             "Add to cart" button (app-add-to-cart)            [platform]
      util/
      api/                   shared types (PageResult, ProblemDetails),
                             mirror the server, no client-only fields          [platform]
    modules/
      <name>/
        api/                 this module's DTO types, mirror the server, no client-only fields
        tour-browsing/       one folder per use-case group, named as on the backend
          tour-list/         a page: named in the routes file, declares its resource
            tour-list.ts
            tour-list.html
            tour-list.scss
          tour-card/         a presentational component, used by the pages next to it
        tour-authoring/
          create-tour/
          my-tours/
          tour-authoring.ts  the group's service: its commands, nothing else
        <name>.routes.ts     the module's routes, lazy-loaded by core/app.routes.ts; the
                             only module file imported from outside the module
```

A module is a flat list of use-case groups. A group is a flat list of component
folders plus at most one service file. That is the whole layout, and it follows the
2025 Angular style guide: organise by feature, never by type, so there are no
`pages/`, `components/` or `services/` folders. Three rules place any file:

1. A group is the set of screens serving one user goal. Reuse the backend's
   application-layer group names (`blog-reading`, `blog-authoring`). A component that
   only appears inside another group's screen lives with that screen; the frontend has
   fewer groups than the backend because it groups screens, not operations. A page's
   commands go into its own group's service even when the backend serves them from a
   different group.
2. Every component gets its own folder inside its group, exactly what
   `ng generate component` produces: `tour-list.ts`, `tour-list.html`,
   `tour-list.scss`, no `.component` suffix. Generate with `ng g c tour-browsing/tour-list`
   from the module folder. A client-only type is exported from the file of the
   component whose input or output uses it; other components import it from there.
3. Queries live in the page as an `httpResource`; commands live in the group's
   service. A page that runs a command reloads its own resource afterwards.

The smart/dumb split is visible in the code rather than in folder names: the routes
file lists every page, a page may inject services, a presentational component injects
nothing. A page may also inject the platform `Analytics` service to record an event
right after a successful command (`shared/analytics/README.md`, in Serbian).

## Rules

- A module may import from its own folder, from `shared/`, and from `core/auth` (the
  current user). Nothing else, and never anything from another module.
- Enforced by `no-restricted-imports` in `eslint.config.js` (`angular-eslint`, flat
  config), one block per module whose regex names the sibling modules. It runs locally with `npm run lint` and in CI on every push to
  `main` or `development` and every pull request. This is a lint rule, not a compiler guarantee. Unlike
  the backend, nothing structurally prevents a violation.
- Routes are lazy-loaded per module with `loadChildren` from `core/app.routes.ts`. That
  file is platform-owned and set up once.
- A module uses another module in exactly two ways. To show the other module's screen,
  navigate to its route with `routerLink`; a URL is plain text, so nothing is imported.
  To show the other module's data, the module's own backend composes it through
  `Contracts` and returns it in the module's own DTO, so the page reads only its own
  module's endpoints, and the page's DTO is mirrored in the module's own `api/`. There
  is no third way: a module never uses another module's component or type, never calls
  another module's endpoints, and never shares state with it. The one exception belongs to
  the platform: `<app-add-to-cart>` in `shared/cart/` adds a tour to the Payment cart from any
  page, so the user is not sent away. A module only places the component; it never injects
  the `Cart` service behind it.
- A module's route paths are its only surface toward other modules. Renaming or
  removing a path another module links to is a cross-team change; flag it.
- The one legitimately shared state is the current user (identity, roles) in `core/`.
  Modules read it; only the platform team writes it.
- Keeping the user logged in is a platform pattern in `core/auth/`, and feature modules do
  nothing for it:
  - The JWT lasts 15 minutes and is kept in `localStorage`. What renews it is an `HttpOnly`
    cookie, which no script can read and the browser sends on its own.
  - `auth-interceptor.ts` adds the JWT to every request, renews an expired one before sending, and
    after a 401 renews it and repeats the request once. Simultaneous requests share one refresh.
  - When the server rejects the refresh, `Auth.endSession(reason)` opens `/login`, which shows the
    message for the reason and returns the user to their page. Any other failure of the refresh,
    such as a lost connection, fails only the request, and the user stays logged in.
  - Tabs follow each other through the browser's `storage` event: a new JWT is taken over, a logout
    leads every tab to the home page, and an ended session leads every tab to `/login`.
  - A feature module sends its requests through `HttpClient` or `httpResource()`, never `fetch`. It
    never reads the JWT, never calls `refresh` or `logout`, never uses the keys `explorer.token`
    and `explorer.session-end`, and never opens `/login` itself after a 401; it shows the usual
    error state.
- "Sign in with Google" on `/login` and `/register` is a platform exception in
  `core/auth/google-button/`: Google's script draws the button inside the component's own element
  (`inject(ElementRef)`), so its template is empty. `google-identity.ts` loads the script once, when
  a page with the button first opens, and hands over the credential, which is never stored or logged.

## The Angular subset

Students learn exactly this subset and the code uses nothing outside it. Adding a
construct means adding a lesson, so treat it as a platform decision.

- Components: standalone, `inject()` for dependencies (never constructor injection),
  `input()` / `output()` signals (never decorators), `host` property (never
  `@HostBinding`), `protected` members read by the template, `readonly` on
  framework-initialised properties.
- Templates: built-in control flow (`@if`, `@for`, `@switch`), `class` and `style`
  bindings. No `*ngIf`, `*ngFor`, `NgClass`, `NgStyle`. No template reference
  variables (`#name`); every value the user types goes through Signal Forms.
- State: `signal()` and `computed()`. `effect()` only when a signal must
  drive something outside the component tree, and it needs a reason. Page-scoped state, including its read resources, lives in the page.
  State that outlives a page lives in a service holding signals, `providedIn: 'root'`.
  Two platform services alone hold an `effect()` with `untracked()`: the analytics service in
  `shared/analytics/`, which reads `Router.lastSuccessfulNavigation` and the consent, and
  `core/notifications/unread-notifications.ts`, which opens and closes the SignalR connection
  as the user changes. `Auth.user` alone gives `computed()` an `equal` function, so that a
  renewed JWT of the same user does not load everything again.
- Types: the typed event map in `shared/analytics/` (`keyof` with a generic parameter) is a
  platform-only construct; students only call `record()` and add names to the map.
- Timers: a page that must repeat something on its own (the chat reloading its messages,
  a position check every 10 seconds) starts one `setInterval` in its constructor and clears
  it with `inject(DestroyRef).onDestroy(...)`, so the timer stops when the user leaves the
  page. Only pages hold timers; presentational components and services never do.
- HTTP: `httpResource()` in the page for reads (it carries loading and error state as
  signals, and a fresh one is created on every visit); `HttpClient` with
  `firstValueFrom` in the group's service for writes. Functional interceptors
  (`HttpInterceptorFn`, `withInterceptors`) in `core/`.
- `httpResource()` outside a page is allowed only in platform components under `shared/`
  (currently `LocationMap`, for the street route) and in the `Cart` service in `shared/cart/`
  (one copy of the cart for the header and every "Add to cart" button), because the logic
  then lives in one place. Feature modules keep their resources in pages.
- One more platform exception: `core/header/explorer-status.ts` keeps the XP and the wallet
  balance as `httpResource()`s, because the header shows them on every page. It and the home dashboard read the modules' existing endpoints; the fields they use
  are listed in `core/module-data.ts` (those of the cart in `shared/cart/cart.ts`), so changing one of those fields is a cross-team
  change. `App` reloads them on the router outlet's `(activate)` event, that is on every
  page change, and `core/header/status-interceptor.ts` after every successful Payment command,
  so the header is right without a page change. Feature modules never import or refresh them.
- The same exception holds for `core/auth/account.ts`: it keeps whether the user's e-mail
  address is confirmed, because `app-confirm-email-bar` shows it above every page. `App`
  asks again on every page change until the address is confirmed.
- Forms: Signal Forms (`form()`, `FormField`, validators from
  `@angular/forms/signals`). No Reactive Forms, no template-driven forms.
- Routing: `router-outlet`, `routerLink`, `routerLinkActive` (with `ariaCurrentWhenActive`,
  only in the header), `loadChildren`, route parameters bound as
  signal inputs via `withComponentInputBinding`; `inject(Router)` only for navigation
  after a command, in the analytics service in `shared/analytics/` to track page views, in
  the header to know which page is open, and in `core/auth/auth.ts` to leave the page when the
  session ends.
  The Games home is the one exception: it sends an administrator, who does not play, on to the
  quizzes.
- After a login or a registration the user returns to the address in `returnUrl`, or home without
  it. The header's links carry the open page with its parameters. A page with its own link to log
  in or register adds it: `routerLink="/login" [queryParams]="{ returnUrl: '/payment/cart' }"`.
- A route may give its page a starting choice through `data`, which arrives as an input like a
  route parameter (`startTab` in `games.routes.ts`, `startSection` in `social.routes.ts`). Every
  route that opens the page then gives it, because an input without a value is `undefined`.
- A page that would lose unsaved work asks before the user leaves: its route has a
  `canDeactivate` that calls the page's `canLeave()`, which opens a `<dialog>` in the page's own
  template and answers with a `Promise<boolean>`. `create-tour` is the only example; adding
  another one is a platform decision.
- Navigation runs as a view transition (`withViewTransitions` in `app.config.ts`,
  platform-owned). The page swaps at once; an element that should move between two pages
  gets a `view-transition-name` in its component's `.scss`, and nothing else is needed. The
  Payment tabs (`payment-navigation`) are the example. Tabs that switch on one page without
  navigating run their change through the platform `TabTransition` service
  (`shared/util/tab-transition.ts`); the Games home tabs are the example. No other
  view-transition code in feature modules.
- When a click opens something elsewhere on the page (a form, a question, a new section), the
  page takes the user there with `focusElement(id)` from `shared/util/focus-element.ts`: it
  scrolls the element to the middle of the screen and focuses it.
- No RxJS in student code. `Observable` appears only as the return type of `HttpClient`
  writes, immediately awaited. The platform's interceptors in `core/` use a few operators,
  because an interceptor must return an `Observable`. No NgRx, no facades.

## Styling

No component library. Styling is plain SCSS, deliberately minimal: elegant defaults in
lean files that students extend, not a design system. The four global partials in
`src/styles/` are platform-owned and short. Theming means editing `_tokens.scss` and
nothing else; every colour, spacing and font value elsewhere refers to a custom property
defined there. The dark theme is the same tokens redefined under
`:root[data-theme='dark']`, so a colour that refers to a token works in both themes.

Where a style goes, in order:

1. A token value changes: `_tokens.scss`.
2. A class used by more than one module: `_components.scss` or `_layout.scss`. Adding a
   global class is shared code and follows the same promotion rule as `shared/`.
3. Everything else: the component's own `.scss`, under default (emulated) encapsulation.
   Never `::ng-deep`.

A new top-level page of a module is added to the module's row under the main nav, in
`core/header/header.ts` (platform-owned). The Tours row also holds the Payment pages a user
reaches while buying or selling tours (bundles, coupons, partner pages, trial analytics); their code and
addresses stay in Payment, whose own tabs hold only the wallet, gift cards and purchased
bundles. While a module is open, `--color-accent` is that
module's ink (`_tokens.scss`), so its primary buttons take the module's colour.

The home page's drawn map animates with the scroll in plain CSS (`animation-timeline`,
`core/home/journey-map/`). It is decoration owned by the platform, not part of the subset;
feature modules do not animate by scroll.

Every page shows its states with the shared classes `.loading`, `.empty-state` (a
page-level list with no items, or a resource that could not load with `role="alert"`: a
centred card with a heading, one line and the action that fits the cause, so 401 offers
"Log in", 403 a page the user may open, any other failure "Try again", and an empty list
the action that fills it), `.empty` (a small list inside a card or form), `.error` (a
field's own error inside `.field` without a role, a failed command with `role="alert"`)
and `.success` (`role="status"`), and uses `.button`, `.badge`, `.card`, `.field`,
`.table` and `.page-head` for what they cover. The guide to follow is
`src/styles/README.md` (in Serbian): when to use each class, with an example to copy.
Its section "Raspored stranice" holds the five layout rules (edit where the content is, open
with content, what waits for an answer first, whole cards as links, nothing offered twice).
Pages are reviewed against it, and a page never writes its own style for something a
shared class already covers.

Do not hand-roll a design system, do not add utility-class frameworks, do not introduce
`shared/ui` wrappers unprompted. Visual consistency across modules is an open problem
assigned to the platform team, and misalignment is an accepted learning experience.

## Conventions

- In feature modules, DTO types mirror the backend's Application DTOs one to one: one
  file per module in `modules/<name>/api/`, shared envelope types in `shared/api/`, so
  the import boundary covers types as well. Client-only types follow rule 2 above.
  There is no `models/` folder; a client-only type with no single owning component is
  a case to raise, not a reason to invent one. There is no generator. The change that alters a DTO on the
  backend also updates the mirrored type in the same commit, and nothing else ever
  touches these files: no client-only fields, no renames, no extra types. Mapping
  rules: enum to a union of string literals, `Guid` and `DateTime` to `string`,
  nullable to `| null`, nested DTO to a nested interface, collection to an array.
  A field the client does not use is still mirrored.
- A page component owns the interaction: it declares its read resource, injects its
  group's service for commands (and `Analytics` to record an event after one succeeds),
  and passes plain values down to presentational components, which take `input()`s and
  raise `output()`s and inject nothing.
- Build-time settings live in `src/environments/`: `environment.ts` for production and
  `environment.development.ts`, which `fileReplacements` in `angular.json` swaps in for
  the development build (`npm start`). Code imports only `environment`. Today it holds
  `analyticsMeasurementId`, the Google Analytics 4 measurement ID (an empty string means
  analytics is off), and `googleClientId`, the client ID of "Sign in with Google" (an empty
  string means the button is not shown and its script is not loaded). The development file
  holds the team's shared `googleClientId`, the same as `GoogleSignIn:ClientId` in the server's
  `appsettings.Development.json`. A developer may put a test analytics ID in the development
  file locally, but never commits it. Adding a setting is a platform decision.
- Do not produce Vitest tests unless specifically instructed. Frontend testing is not
  taught; it is a platform-team assignment.
