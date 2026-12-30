# Backend

Mandatory patterns for `backend/`. The root `AGENTS.md` holds the project context and
the rules that apply to both tiers; this file adds the backend-specific ones. If a
pattern you are about to write is not described here, stop and ask.

## Shape

One deployable ASP.NET Core host. One database (plus one rebuildable graph, see Graph
store). One schema per module. No foreign keys across schemas. A module refers to another
module's data by ID only and resolves it through that module's public surface, never with
a join.

```
backend/
  Explorer.slnx                    solution (slnx format)                    [platform]
  Directory.Build.props            net10.0, Nullable, TreatWarningsAsErrors  [platform]
  Directory.Packages.props         central package versions                  [platform]
  Host.Api/                        composition root: program, JWT validation,
                                   exception middleware, OpenAPI + Scalar,
                                   GET /health                               [platform]
  Host.Tests/                      ArchUnitNET architecture tests            [platform]
  Shared/
    Shared.Domain/                 Entity, AggregateRoot, PageResult,
                                   DomainException, NotFoundException,
                                   ServiceUnavailableException              [platform]
    Shared.Api/                    ClaimsPrincipal.GetUserId()               [platform]
    Shared.Infrastructure/         AddModuleDbContext (Npgsql, schema-per-
                                   module, per-schema migrations history),
                                   NamedCache with hit/miss counters and
                                   LastKnown (see Caching), SingleFlight and
                                   AddExternalService (see
                                   External services), EmailQueue (see
                                   Email)                                    [platform]
    Shared.Tests/                  ExplorerApiFactory (per-assembly test DB,
                                   reseed incl. caches, ClearCaches for a
                                   module without a database, test JWTs),
                                   WellKnownUsers                            [platform]
  Modules/
    Identity/
      Identity/                    single project, platform-owned, see below [platform]
      Identity.Contracts/          IIdentityApi, the only part other modules
                                   may reference                             [platform]
      Identity.Tests/                                                        [platform]
    Administration/
      Administration/              single project, platform-owned: overview
                                   and clearing of every NamedCache, for the
                                   administrator; no database                [platform]
      Administration.Tests/                                                  [platform]
    Recommendations/
      Recommendations/             single project, platform-owned: people a user
                                   could know and tours to take next, from a
                                   Neo4j graph; no controllers, see Graph
                                   store                                     [platform]
      Recommendations.Contracts/   IRecommendationsApi, the only part other
                                   modules may reference                     [platform]
      Recommendations.Tests/                                                 [platform]
    <Name>/
      <Name>.Api/                  API controllers, speaking Application DTOs
      <Name>.Application/          services, DTOs, mapper profile (AutoMapper), port interfaces
      <Name>.Contracts/            inter-module interface, where modules interact through RPC
      <Name>.Domain/               entities, value objects, domain services, invariants
      <Name>.Infrastructure/       Persistence/ (DbContext, EF config, repositories,
                                   migrations, module initializer), DI. Future non-persistence
                                   adapters (e.g. an external API client) get sibling folders
      <Name>.Tests/                Unit/ and Integration/ folders
```

Tests live inside the module folder they test, so a team's ownership is one folder. There
is no separate tests tree; the arch tests sit in `Host.Tests` beside the host.

Five source projects per module. That is deliberate: `<Name>.Api` referencing only
`<Name>.Application` means an endpoint physically cannot name the `DbContext`, so the
usual novice shortcut of querying the database straight from an endpoint does not compile.
The compiler enforces the layering instead of a reviewer having to spot it.

## Reference rules

- `Domain` references `Shared.Domain` and nothing else. No EF Core, no ASP.NET.
- `Application` references `Domain` and its own `Contracts`. Never `Infrastructure`,
  never ASP.NET.
- `Contracts` references nothing. Primitives, IDs, and contract types built from them.
- `Api` references `Application` and `Shared.Api`, plus
  `<FrameworkReference Include="Microsoft.AspNetCore.App" />`.
- `Infrastructure` references `Application`, `Domain`, and `Shared.Infrastructure`.
- A module may reference another module's `Contracts` project and nothing else from it.
- No module references the `Identity` project. Other modules carry a `UserId` as a plain ID,
  and a module that needs to show or find users references `Identity.Contracts` from its
  `Application` project, like any other module's `Contracts`.
- `Host.Api` references every module's `Infrastructure` (for DI) and `Api` (for controller
  discovery), plus the `Identity` project.

Verified by ArchUnitNET in `Host.Tests` and run in CI. If you add a project reference,
expect the arch tests to have an opinion about it.

## Project SDKs and build

Only `Host.Api` uses `Microsoft.NET.Sdk.Web`. Every other project, including `<Name>.Api`,
is a plain `Microsoft.NET.Sdk` class library. `<Name>.Api` gets the ASP.NET types through a
`FrameworkReference`, not a NuGet package, so there is no version to drift.

Central package management: `Directory.Packages.props` pins every version; project files
carry versionless `PackageReference` lines. Transitive pinning is on, so a `PackageVersion`
for a package no project references directly (the `Transitive pins` group) raises that
transitive dependency to a patched version; each pin says why and when it can go.
`Directory.Build.props` turns on nullable
reference types and treats warnings as errors, solution-wide. Both files are
platform-owned.

AutoMapper is pinned to 16.1.1 and runs without a license key; this is a settled
platform decision. Do not change the version or add a license key. Two known advisories
against 16.1.1 are suppressed in `Directory.Packages.props`, with the reason next to them;
a new advisory still fails the build and is a platform decision, not something to suppress
in passing.

## Identity

Identity is a deliberate exception to the module structure: one platform-owned project
that students use but never modify or reference. It holds ASP.NET Core Identity on the
`identity` schema, register/login endpoints issuing JWTs, login sessions, and role seeding at
startup (`administrator`, `explorer`); the details live in the project itself.

Its only surface toward other modules is `Identity.Contracts`: `IIdentityApi` searches
explorers by display name, returns display names by ID, and tells whether a user exists,
whether a user is an explorer, and whether the user's e-mail address is confirmed. It is implemented inside `Identity` and registered by
`AddIdentityModule`. The user name is the e-mail address, so a display name is the part
before the `@`, unique regardless of case; the full address, password and list of roles
never leave Identity.

An account that has not confirmed its address may browse, but not buy: Payment asks
`IsEmailConfirmedAsync` at checkout and when a gift card is bought. The answer is never
cached and is not in the JWT, because a token would keep the old answer.

**Login cookie.** A JWT lasts 15 minutes (`Jwt:ExpirationMinutes`), with no clock skew
allowed when `Host.Api` checks it, and is returned in the body.
The refresh token that renews it lasts 7 days and travels only in a cookie, which is the one
cookie in the project; another one is a platform decision.
- It is `HttpOnly`, `SameSite=Strict`, limited to `/api/identity`, expires with the token, and is
  `Secure` when the request is HTTPS. `RefreshTokenCookie` is the only class that touches it.
- The refresh token is never in a body, a DTO, the JWT, or a log. The database keeps only its hash.
- `refresh` and `logout` have no `[Authorize]`: the cookie authenticates them, because the JWT may
  already have expired. A rejected refresh is a 401 whose ProblemDetails carries a stable `reason`.
- The `Session` aggregate holds the rules. Its `Refresh` returns an outcome instead of throwing,
  because a reused token ends the session, and that must be saved although the request is rejected.
- `UserManager` saves on its own, so a new password and the end of all sessions share an explicit
  transaction (`IUnitOfWork.BeginTransactionAsync`), and so do a new account made by Google sign-in,
  its role and its Google link. Everywhere else one `SaveChangesAsync` is enough.

What matters outside it: token validation is configured in `Host.Api`; role checks are
`[Authorize(Roles = ...)]` attributes on controllers or actions. Controllers read the
caller's ID with `User.GetUserId()` from `Shared.Api` and pass it to application
services as an explicit `Guid userId` parameter. There is no ambient current-user
abstraction.

Migrations are added with `dotnet ef` (tool manifest in `.config/`), e.g.
`dotnet ef migrations add X --project Modules/Identity/Identity --startup-project Host.Api --context IdentityModuleDbContext`.
`--context` is required because `Host.Api` registers every module's `DbContext`.

## Application layer patterns

**No MediatR. No CQRS in the read-model sense.** What we keep is command/query separation
as a structuring discipline: a method either changes state and returns little, or returns
data and changes nothing. Never both.

The application layer is organized by use case, not as a mirror of the domain. Below the
application layer the code is shaped by data: aggregates own the domain, the persistence,
and the test seeds. From the application layer outward it is shaped by use cases:
application classes, controllers, and integration tests.

Related use cases form a group with its own folder and use-case-named classes:

- `<UseCaseGroup>Service` for commands. Public sealed class, no interface. Constructor
  injects `I<Aggregate>Repository` and `IUnitOfWork`. A command method loads the
  aggregate, calls a method on it, and saves once.
- `<UseCaseGroup>Queries` for reads. Public sealed class, no interface. Constructor
  injects `I<Aggregate>ReadRepository`, plus `I<Aggregate>Repository` when a read needs a
  domain-computed value, plus other modules' contracts when it composes data across
  modules. Returns DTOs, never mutates, never saves (an architecture test forbids a
  `*Queries` class from depending on `IUnitOfWork`).

Exploration, for example, has `TourAuthoring` and `TourBrowsing`. Group names often
start with the aggregate name because use cases cluster around aggregates, but a group
spanning aggregates is named after the use case alone. Controllers only ever inject
these service and queries classes; command/query separation lives one level down, in
the two repository interfaces.

**DTO placement.** A DTO is born in the use-case folder that accepts or returns it and
moves to the aggregate-named folder (`Application/Tours/`, which also holds the two
repository interfaces) only when a second group needs it — the same promotion rule as
for `Shared`, one level down.

Business rules live in the domain, not in the service. A service method that contains an
`if` about business state is a smell; move it into the aggregate.

**Interfaces.** An interface earns its place when it points a dependency arrow backwards,
or when the caller lives in a different module. Otherwise write a sealed class. Do not
create `IOrderService` next to `OrderService`; `Api` already depends on `Application`, so
there is nothing to invert and the interface hides nothing.

Interfaces that do belong, all declared in `Application` and implemented in
`Infrastructure`:

- `I<Aggregate>Repository` for the write side, returning aggregates
- `I<Aggregate>ReadRepository` for the read side, returning DTOs
- `IUnitOfWork`

Plus `I<Name>Api` in `Contracts`, implemented in `Application`.

**Repositories.** One per aggregate root, concrete and named. No `IRepository<T>`, no
`Find(Expression<Func<T, bool>>)`, no `IQueryable` crossing out of `Infrastructure`. Methods
are named after what the module actually needs and return aggregates.

**Unit of work.** `IUnitOfWork` has a single `SaveChangesAsync` method. The module's
`DbContext` implements it, which requires no code because the method is already there.
Commands call it exactly once, at the end. This is the transaction boundary.

**Read side.** `I<Aggregate>ReadRepository` is implemented in `Infrastructure` by
projecting directly to DTOs. Aggregates may also expose side-effect-free
query methods that return values derived from their own state; commands use them as guards,
and a read use case may reuse them instead of duplicating the derivation in SQL.

Deciding how to answer a request, in order:

1. Does it change state? Command: the service loads the aggregate, calls a method on it,
   saves once.
2. Is it a list or view of things to display? Query: project through the read repository.
   Never load aggregates to display them.
3. Is it a derived value one aggregate can answer from its own state? Query: load the
   aggregate through `I<Aggregate>Repository` inside the queries class, call its query
   method, wrap the value in a DTO, and do not save. When the derivation is a rule that
   spans several aggregates and therefore lives in a domain service, the queries class
   loads each of those aggregates through its `I<Aggregate>Repository` and calls the
   domain service instead (Payment's `ShoppingCartQueries.GetMyCartAsync` with
   `CartPricing`). The rule is not repeated as a projection in SQL.

The hard rule behind all three: queries never mutate and never call `SaveChangesAsync`.
Do not write a `CanX()` next to every command speculatively; the command throwing is the
check, and the query method appears only when a real read use case asks for it.

A list query whose result can grow unbounded returns `PageResult<T>` from `Shared.Domain`
and takes `page` and `pageSize`, clamped in the queries class; a naturally small list
(an author's own tours) may stay unpaged.

**Fat service guard.** If a service passes roughly seven public methods, raise it: the
use-case group has grown too broad and should split into smaller groups.

## Caching

Caching is the exception, not a default: introduce a cache only when a spec asks for one.

**Policy.**
- Cache only data that is displayed. Never cache data the system decides on, whether
  someone may do something (pay, access, spend a quota): wallet balances, purchased tours,
  user roles, and daily quotas are never cached.
- Only the module that owns the data caches it. The module decides what it caches, under
  which key, and when an entry goes. A module asking through `Contracts` never knows a
  cache exists, so adding one changes no contract.

**How a module introduces its cache.**
- A port named after the use case's need (`IWalkingRouteCache` with `Find` and `Store`, not
  a generic get/set), declared where the module's other ports live (`Application`; `Core`
  in Maps, Weather and Identity) and used by the class that answers the read: the queries
  class, or in Identity the contract implementation `IdentityApi`. That class decides what
  is stored: a failure or an empty answer is not.
- An adapter in `Infrastructure` over the concrete shared
  `NamedCache<TKey, TValue>` from `Shared.Infrastructure` (`Shared.Infrastructure.Caching`),
  registered in `AddXxxModule` with `AddNamedCache<TKey, TValue>(configuration, "<Name>")`.
  The key compares by value: a value object (`Maps.Core.RouteLocations` is the reference),
  or a plain `Guid` when one ID is the whole key (Identity's `DisplayNameCache`).
- Settings under `Caching:<Name>` in `Host.Api/appsettings.json`: `EntryLifetime` (a
  `TimeSpan`, e.g. `"1.00:00:00"`) and `MaxEntries`. Every entry expires; when the cache is
  full, the entry unused for the longest time is dropped. The cache lives in the memory of
  one server instance and is empty after a restart.
- Every lookup counts as a hit or a miss, from server start; `NamedCache` exposes the
  counts, its entry count, and the hit ratio (hits over all lookups, `null` before the
  first lookup). Clearing removes the entries and keeps the counts. The platform's
  `Administration` module shows every registered `NamedCache` to the administrator and
  clears one by name, so a new cache appears there with no further code.
- A cache in front of an external service may keep last known answers as well (Maps is
  the reference): a second cache, registered with `AddLastKnownCache<TKey, TValue>(
  configuration, "<Name>LastKnown", "<Name>")`, holds `LastKnown<TValue>` so its type
  differs from the fresh cache's, and its lifetime must be longer (checked at startup).
  The port's `Store` writes to both, and `FindLastKnown` is asked only when the outcome
  is unavailable with the reason `Unavailable` or `QuotaExhausted`. On an HTTP path the
  module's own DTO says the answer is stale; behind `Contracts` it is returned as a normal
  answer, so the contract does not change. A no-result answer is not kept here either.
- Concurrent requests for the same missing key share one call to the external service
  through `SingleFlight<TKey, TResult>` from `Shared.Infrastructure.ExternalServices`, a
  singleton registered in `AddXxxModule`. The class that answers the read wraps the call
  and the `Store` in one private method and runs it with `RunOnceAsync`, so the entry is
  in the cache before the waiting requests get the result. Every request still looks in
  the cache first, so each counts as a hit or a miss as before.
- `ExplorerApiFactory.Reseed` clears every named cache, so integration tests need nothing
  extra. A module without a database has no `Reseed`; its `BaseIntegrationTest`
  constructor calls `Factory.ClearCaches()` instead (Weather is the reference). The
  shared mechanism's expiry and eviction are already tested. A module tests its own cache
  at its public entry point: through HTTP, where a fake out-of-process service counts
  calls (Maps), or through the contract, asserting that the answer is the same with and
  without cached entries (Identity, see Testing) or, behind an external service, that the
  fake of its port is not called again (Weather). Database queries are not counted.

## External services

Every call to a service outside the application goes through the shared support in
`Shared.Infrastructure/ExternalServices/`; its README is the how-to. Never `new HttpClient`,
never a hard-coded address, timeout, User-Agent, or key.

- Settings under `ExternalServices:<Name>` in `Host.Api/appsettings.json`: address,
  User-Agent, authentication (`None`, `Header`, `Query`), timeouts, requests per second,
  optional daily quota, retries, circuit breaker. The key is bound from user-secrets or
  `ExternalServices__<Name>__ApiKey`, never read by hand and never written to a log or a
  message. Settings are checked at startup; a required service without a key stops it.
- A port returning `ExternalServiceResult<T>` (success, no result, or unavailable with a
  reason), an adapter in `Infrastructure` that takes the `HttpClient` and calls through
  `ExternalServiceCall.GetAsync`, and `AddExternalService<TPort, TAdapter>(configuration,
  "<Name>")` in `AddXxxModule`. The adapter only reads the answer; limits, retries,
  timeouts, quota, and turning failures into outcomes belong to the shared support.
- The class that uses the port decides what each outcome means: on an HTTP path no result
  is usually `NotFoundException` and unavailable is `ServiceUnavailableException`; behind
  a `Contracts` method the outcome is returned as a contract value, never thrown.
- `GET /health` in `Host.Api` reports each registered service's known state without
  calling it.
- Tests follow "Test doubles": integration tests swap in a hand-written fake of the port.

## Graph store

`Recommendations` keeps follows, club memberships, completed tours and purchases as a graph
in Neo4j, because "whom do the people I follow follow" is one short query there. No other
module uses Neo4j or references `Neo4j.Driver`.

- The graph holds identifiers and links only, plus the time a tour was completed, which gives
  the order of a user's tours. Names and everything else stay with their owner.
- It is a copy, never a source of truth: it may be deleted at any time and is rebuilt from
  `ISocialApi`, `IExplorationApi` and `IPaymentApi`. Data that cannot be rebuilt (dismissed
  people and tours, and who opted out) is in PostgreSQL.
- A rebuild replaces the whole graph in one transaction, with parameterised `UNWIND`
  batches. Only features of Neo4j Community are used, with its single database `neo4j`.
- It is optional locally. With an empty `Neo4j:Uri` or `Neo4j:Password` the application runs
  normally and the contract answers `Unavailable`, a contract value like any other
  unavailable service; an unreachable graph gives the same answer within seconds. The
  password comes from user-secrets or `Neo4j__Password`, never from a file in the repository.
- The answer may be one rebuild old, so the asking module checks against current data
  whatever must hold when it is shown (Social's `FollowSuggestingQueries`, Exploration's
  `TourSuggestingQueries`).
- `ExplorerApiFactory` turns the graph off. Only `Recommendations.Tests` turns it on, and
  its `[Neo4jFact]` tests are skipped where no password is set; CI always runs them.

## Periodic background job

Work that repeats without a request is a `BackgroundService` in the module's
`Infrastructure`; `GraphRefreshJob` in Recommendations is the reference. Adding another one
is a platform decision.

- The job only decides when. The work is one method of an application service, resolved from
  a new scope for each run, because `DbContext` and contracts are scoped.
- Interval and delay are settings in `Host.Api/appsettings.json`, checked at startup.
- Each run catches and logs every exception: one that leaves `ExecuteAsync` stops the host.
- Hosted services start in registration order, so a job that reads other modules belongs to
  a module that `Host.Api` registers last, after their initializers have migrated.
- A test host removes the job and calls the application service itself.

## Email

Every message goes through the shared `EmailQueue` from `Shared.Infrastructure.Email`;
never `new SmtpClient` in a module. A class takes `EmailQueue` in its constructor and calls
`Enqueue(new EmailMessage(recipient, subject, body))`, which returns at once.
`EmailSendingService`, a hosted service, sends the messages one by one and repeats a failed
attempt (three attempts, with a growing pause).

- The queue lives in the memory of one server instance: messages still waiting when the
  server stops are lost. That is a settled trade-off instead of scheduled jobs, so queue only
  a message the user can ask for again (a confirmation link, a password reset). A message
  that must arrive, such as a receipt, is a platform decision first.
- Settings under `Email` in `Host.Api/appsettings.json`, checked at startup. The SMTP password
  comes from user-secrets or `Email__Smtp__Password`.
- In development messages go to Mailpit, a local mail server that delivers nothing and shows
  every message at `http://localhost:8025`. It is installed natively, like PostgreSQL, and
  listens on port 1025. The application starts without it; a message is then given up after
  its attempts and the failure is logged.
- `Delivery` set to `Folder` writes each message to a text file instead, in
  `backend/sent-emails/` (gitignored, it holds working links). `ExplorerApiFactory` uses it with
  a temporary folder, so tests and CI need no mail server.
- Never log a message's body: it can carry a link that opens an account.
- Tests replace the port `IEmailSender` with a hand-written fake that keeps the messages
  (Identity's `FakeEmailSender`). A message arrives after the response, so the test waits
  for it.

## Validation and errors

There is no validation layer at the API. Request binding does type-shape checking and
nothing more; the domain is the sole authority on what valid means. Invariants are
enforced in aggregate constructors and methods, which throw `DomainException` (or
`NotFoundException` where a referenced thing does not exist). One platform-owned
middleware in `Host.Api` maps `DomainException` to 400, `NotFoundException` to 404,
`ServiceUnavailableException` (an external service cannot answer now) to 503, and anything
else to a logged 500, all as ProblemDetails. Services and controllers contain no
try/catch and no validation code.

## Events

There are none. Modules communicate synchronously through `I<Name>Api` in `Contracts`.
No domain events, no integration events, no in-process bus. If a real cross-module
reaction need appears mid-semester, introducing a bus is a platform-team decision at that
point, not machinery installed in advance.

One narrow exception to asking instead of pushing: after a successful `SaveChangesAsync`,
the Social commands that change follows or memberships call
`IRecommendationsApi.RequestRefresh()`. It carries no data, only records that links changed,
and losing it is harmless because the graph is rebuilt every hour anyway. A new Social
command that changes follows or memberships calls it too. This is not a pattern to copy.

A contract may expose commands as well as queries. A cross-module command runs in the
callee's own transaction, so there is no atomicity across modules. This is a known and
deliberately accepted trade-off: it keeps inter-module calls on the RPC model students
already know, and the consistency gap is planned course material mid-semester, alongside
distributed transactions. Do not introduce compensating machinery for it.

## Controllers

Attribute-routed API controllers in `<Name>.Api`, one per use-case group, marked
`[ApiController]` and routed under `api/<name>/...`. Controllers serving the same
aggregate share its route prefix (`TourAuthoringController` and `TourBrowsingController`
both route under `api/exploration/tours`) and must never declare the same verb and
route twice. Each `Api` project exposes one
`Add<Name>Controllers(this IMvcBuilder)` extension that registers its assembly as an
application part; `Host.Api` calls `AddControllers()` once and chains these. Controllers
inject the application service or the queries class directly. An action does exactly three
things: bind the request, call one application method, map the result to an HTTP response.

Actions return `ActionResult<T>`, never bare `IActionResult`: the OpenAPI document is
generated from the action signatures, so an untyped action documents nothing.

Controllers bind and return the module's Application DTOs directly; there is no second
set of request/response types in `Api`. The Application DTO is therefore the wire
contract, and the frontend's mirrored `api/` types change in the same commit when it
changes. An Api-local record
is the exception, introduced only when the wire shape genuinely diverges from the
application shape, and it needs a reason. DTOs never move to `Contracts`, and actions
never return domain entities (the arch tests enforce the latter).

## Visibility

`Contracts` faces other modules, `Api` faces the outside world; keep the two public
surfaces separate. A module's own DTOs never belong in `Contracts` — contract types are
separate, negotiated, and deliberately minimal. A module that receives another module's
contract type maps it into its own Application DTO; a contract type never crosses the
module's HTTP API, so the frontend only ever mirrors the module's own DTOs.

`Infrastructure` types are `internal` except the `AddXxxModule` extension method. The
`DbContext`, repositories, query implementations, and EF configurations are all internal,
with `InternalsVisibleTo` for the module's test project (declared in the `.csproj`).
Domain and Application types are public because sibling projects in the same module need
them.

## Testing

xUnit with FluentAssertions, pinned to FluentAssertions 7 (the last Apache-licensed line;
do not bump to 8 without a licensing discussion). One test project per module with
`Unit/` and `Integration/` folders. Test projects are exempt from the module reference
rules; they may reference `Host.Api`, `Shared.Tests`, and other modules' test projects.

**What gets a test.** Decided before any test is written:
- Domain rules or complex algorithms with few collaborators (aggregates, domain services,
  complex local technical experts): unit tests.
- Coordination of collaborators (application services): integration tests through HTTP,
  never unit tests with mocked repositories.
- Trivial or pass-through code (properties, DTOs, mapping, repositories, unit of work,
  controllers, thin library wrappers): no test of its own.
- A class that both coordinates and holds a rule: move the rule into the domain first.

Each rule is tested once, at the lowest level where it lives. A command's integration
tests cover the success case and one rejection per layer that can reject the request
(authentication, role, application service, domain).

**What a test asserts.** Keep a test only if a plausible code change could break it;
coverage is not a goal. Assert what the caller observes (return value, state, exception
type, status code, body, stored row), never implementation details (exception messages,
private state, call order). Test through the public entry point another layer calls;
objects an aggregate creates and owns are tested through the aggregate.

**Shape.** Names are domain sentences in snake_case, with no class, method, HTTP verb, or
status code. Arrange, Act, and Assert are separated by blank lines, without comments. Act
is one call, or one HTTP request; needing two means the aggregate lacks a method,
otherwise split the test. Repeated unit-test setup goes into a private method of the test
class; variations of primitive inputs use `[Theory]`. Tests share no mutable state.

**Integration tests.** Each concern has one channel. State enters only through seeds,
restored by `Reseed` before every test. The action is the single HTTP request.
Observation goes through `Factory.CreateContext<TContext>()`, read-only, opened in a
`using` where it is needed and never reused across Act. Never prepare state through
another endpoint or by writing through a context.

**Contracts without an endpoint.** A `Contracts` method that no HTTP endpoint of the
module exposes (Identity's `IIdentityApi`) is tested directly: the test opens a scope on
`Factory.Services`, gets `I<Name>Api` from it, and the Act is the one call to the contract
method. State that a test needs from an earlier call goes into Arrange through the same
contract, and the test observes only the returned value.

**State outside the database.** State that lives in a host singleton instead of the
database (entries in a `NamedCache`) has no seed. The test gets the object from
`Factory.Services` (through a scope when it is scoped) and writes the state directly in
Arrange; the Act is still the one HTTP request or contract call. This is the same pattern
as the `IIdentityApi` contract test above, and Administration's
`CacheAdministrationCommandTests`, which stores entries straight into a cache before
clearing it, is the HTTP example. These objects are shared across the tests of the
assembly, so assert counts relative to a value read in Arrange.

**Seeds.** `Integration/Seeds/` holds one static class of named instances per aggregate
and a module class gathering them in `All`. Instances are built only through
constructors and domain methods, as linear statements without branching, helpers, or
parameters; the name states the state, and a variation is a new instance. Tests refer to
rows by instance ID. Seed instances belong to integration tests and are never mutated
outside their static constructor.

**Assertions.** Commands: assert the response, then the database. Success requires the
written consequence; a rejection that reached the application layer requires its
absence; authentication and role rejections check only the response. Counts are
relative to a count read in Arrange. Queries: HTTP only, never a literal count; derive
expectations from seed `All`, or assert shape and membership by seeded ID. Read bodies
with the base class's `JsonOptions`.

**Wiring.** One `BaseIntegrationTest.cs` per test project: factory subclass, the
`Integration` collection fixture, and the abstract base class. Integration folders
mirror the application layer's use-case groups, with `<Group>CommandTests` and
`<Group>QueryTests` side by side. Feature-module tests authenticate with
`Factory.CreateClientFor(userId, role)` and `WellKnownUsers`; only `Identity.Tests`
uses the real register and login endpoints.

**Test doubles.** Only for an out-of-process dependency whose effects other systems see
and that has no test instance. Never for the database or the module's own classes. Load
counts as an effect: a shared public service with a usage limit (Maps' OSRM server, one
request per second) is replaced too, because every test run would spend other users'
capacity. The double is a hand-written fake class in the module's test project,
implementing the module's own port interface, and the module's factory subclass swaps it
in from `ConfigureWebHost` with `ConfigureTestServices` (`RemoveAll`, then register the
fake). `Maps.Tests` (`FakeRoutingService`, `MapsApiFactory`) is the reference.

Architecture tests in `Host.Tests` use ArchUnitNET and encode the reference rules above.
The module list in `BaseArchitectureTests` is the only place they change when a module
is added.

## Conventions

- Each module wires itself through exactly two extensions, both called by `Host.Api` and
  nothing else: `AddXxxModule(IServiceCollection, IConfiguration)` in `Infrastructure`
  (which registers the module's `DbContext` on its own schema via `AddModuleDbContext`)
  and `Add<Name>Controllers(IMvcBuilder)` in `Api`.
- EF mapping configuration is one static class per aggregate, `<Aggregate>Configuration`,
  exposing a `Configure<Aggregates>(this ModelBuilder)` extension and holding one private
  method per mapped type. `OnModelCreating` calls one extension per aggregate; inner
  entities never get a configuration class of their own.
- A list of another aggregate's IDs held by an aggregate (a cart's entered coupons) is
  mapped as a PostgreSQL primitive collection (`uuid[]`), with `HasDefaultValueSql("'{}'::uuid[]")` so the migration succeeds on existing rows;
  see `ShoppingCartConfiguration` in Payment and `ChatConfiguration` in Chats. Anything
  that has its own properties is an owned entity, not a primitive collection.
- Aggregates generate their ID in the constructor (`base(Guid.NewGuid())`), never via EF
  value generation; seed data and tests depend on IDs existing before save.
- Local development configuration (connection string with `postgres`/`admin`, dev JWT
  key) lives in `appsettings.Development.json`. Production values are deliberately blank
  in `appsettings.json`.
- The OpenAPI document is at `/openapi/v1.json`; Scalar's browsable UI is at `/scalar`
  in development.
- No C# primary constructors. Dependencies are assigned to `readonly` fields in an
  explicitly written constructor, because constructor injection in that form is the
  prior knowledge students arrive with.
- No `CancellationToken` parameters in our own code, and tokens are not forwarded to
  framework calls. They appear only where a framework interface forces them into a
  signature (e.g. `IHostedService`), where they are accepted and ignored. Two
  exceptions. A `BackgroundService` passes its `stoppingToken` to the waits between runs,
  otherwise the host could not stop. A `DelegatingHandler` (and the shared rate limiter)
  must pass the token it receives on to `base.SendAsync` (or the wait it starts), because
  the resilience timeouts of an external service end a call by cancelling that token.

## Migrations

Each module's migrations live in `<Name>.Infrastructure/Persistence/Migrations/` and are
applied by the module initializer at startup; there is no `database update` step. A
migration and the model snapshot are only ever added and removed through `dotnet ef`
(`--context <Name>DbContext`), never written, edited, or merged by hand. The steps are
in `docs/protocols/migracije-lokalni-rad.md`.

Several branches may change the same module's model at once. Before merging the target
branch into a branch that carries a migration, check whether the target branch received a
migration of the same module in the meantime. If it did, or if a merge reports a conflict
on the snapshot, do not resolve it: follow `docs/protocols/migracije-resavanje-konflikata.md`,
which removes the branch's migration, merges, and regenerates it on top. A snapshot that
merges without a conflict is not evidence that the migrations are compatible. CI rejects a
pull request whose migration was generated without a migration of the same module that is
already on the target branch.

## Still open, ask before choosing

- **Mocking library.** The first test double (Maps) is a hand-written fake, which covers
  a port with one method and two outcomes. A library is chosen only when a port appears
  that a hand-written fake cannot cover simply.
