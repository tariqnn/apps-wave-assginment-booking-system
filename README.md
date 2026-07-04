# Booking Management Service

A small internal API for booking shared resources (meeting rooms, equipment, etc.), plus an
Angular frontend that exercises it end to end. Built for the Dixels / Apps Wave backend
engineering take-home.

## Stack

- **Backend:** .NET 10 Web API, EF Core (SQL Server / LocalDB), MediatR, FluentValidation, AutoMapper
- **Frontend:** Angular 19 (standalone components), plain SCSS
- **Tests:** xUnit (+ Moq) for unit tests, a separate xUnit project for one real-database
  integration test

## Project layout

```
backend/
  src/
    BookingManagement.Domain          entities, enums, domain exceptions
    BookingManagement.Application     MediatR commands/queries, DTOs, validators, service/repo interfaces
    BookingManagement.Infrastructure  EF Core DbContext, Fluent API config, repository, unit of work
    BookingManagement.Api             controllers, global exception handler, DI wiring, Swagger
  tests/
    BookingManagement.UnitTests         no DB required
    BookingManagement.IntegrationTests  needs SQL Server LocalDB — proves the concurrency guard
frontend/
  booking-frontend/                   Angular app
```

Request flow: `Controller → MediatR → Handler → IBookingService (business rules) → IBookingRepository (EF Core) → SQL Server`.
The service layer owns overlap checking and cancellation rules; the repository is pure data
access; MediatR handlers are thin glue between the two so the API layer never talks to EF Core
directly.

## Running it

### Backend

Requires the .NET 10 SDK and SQL Server LocalDB (`MSSQLLocalDB`, installed by default with
Visual Studio / SQL Server Express tooling on Windows).

```bash
cd backend
dotnet tool install --global dotnet-ef   # first time only
dotnet ef database update --project src/BookingManagement.Infrastructure --startup-project src/BookingManagement.Api
dotnet run --project src/BookingManagement.Api --launch-profile http
```

API comes up on `http://localhost:5055`, with Swagger UI at `http://localhost:5055/swagger`.

Run the tests:

```bash
cd backend
dotnet test                                                    # everything
dotnet test tests/BookingManagement.UnitTests                  # no DB needed
dotnet test tests/BookingManagement.IntegrationTests           # needs LocalDB, proves the concurrency guard
```

### Frontend

```bash
cd frontend/booking-frontend
npm install
npx ng serve --port 4200
```

Open `http://localhost:4200`. It talks to the API at `http://localhost:5055/api`
(`src/environments/environment.ts`) — CORS is already open for `localhost:4200` on the API side.

## API

| Method | Route | Description |
|---|---|---|
| `POST` | `/api/bookings` | Create a booking. Body: `{ resourceId, userId, startUtc, endUtc }`. `201` + the booking, `400` on validation failure, `409` on overlap. |
| `GET` | `/api/bookings?resourceId=&from=&to=&includeCancelled=&page=&pageSize=&sortBy=&descending=` | Bookings for a resource. `from`/`to` filter by intersection with the window; `sortBy` is one of `startUtc` \| `endUtc` \| `createdAtUtc`. Returns `{ items, totalCount, page, pageSize }`. |
| `DELETE` | `/api/bookings/{id}` | Cancels (soft-deletes) a booking. `204` on success, `404` if unknown, `409` if already cancelled. |

All errors come back as [RFC 7807](https://www.rfc-editor.org/rfc/rfc7807) `ProblemDetails`
(`title`, `detail`, `status`, and `errors` for field-level validation failures), produced by a
single global exception handler (`GlobalExceptionHandler : IExceptionHandler`) so controllers
have no try/catch of their own.

## Design write-up

**A — Overlap definition.** A booking occupies the half-open interval `[Start, End)`. Two
bookings overlap iff `StartA < EndB && StartB < EndA`. Concretely: a booking that ends at 11:00
does **not** collide with one starting at 11:00 — back-to-back bookings are allowed, matching how
calendar tools generally behave. This is implemented once as `Booking.OverlapsWith` and mirrored
in the repository's SQL-side overlap query and the retrieval date-range filter, so there's a single
definition of "overlap" rather than three slightly different ones.

**B — Concurrency assumptions.** Two different requests can legitimately try to book the same
resource for overlapping windows at the same instant — that's the scenario the extension task
covers (see below). I assumed a single SQL Server instance is the source of truth and that
serializing writes *per resource* (not globally) is an acceptable cost for correctness.

**C — Where this breaks at scale.** The first bottleneck is the per-resource write lock
(`sp_getapplock`): a single hot resource (say, one popular meeting room) serializes all of its
writes through one lock, so throughput for *that resource* is capped by transaction latency, not
by the database's overall capacity. Reads scale fine (the `(ResourceId, StartUtc, EndUtc)` index
covers both the overlap check and the retrieval query), but a single SQL Server instance is
eventually a ceiling for both reads and writes as the number of resources and bookings grows.

**D — Evolving into a distributed system.** I'd split reads and writes: keep a single
write-owner per resource (e.g. shard resources across booking-service instances by `ResourceId`
hash, or route writes through a message queue keyed by resource so they're processed
sequentially per resource) while scaling read replicas horizontally. The per-resource lock
generalizes naturally to a distributed lock (Redis `SET NX`/Redlock) or to an actor-per-resource
model if resources map cleanly to actors. Cancellation and audit events would move onto an event
stream so downstream consumers don't hit the primary database directly.

**E — Tradeoff prioritized.** Correctness first, then simplicity, and performance third. A
double-booked meeting room is a real, visible failure for users, so the overlap and concurrency
guarantees aren't negotiable. Given that, I kept everything else about the design as simple as it
could be — one table, one index, `sp_getapplock` instead of a bespoke locking service, no CQRS
read model — since none of that complexity was justified by the actual requirements.

## Extension task: Concurrency

**The race:** two requests both call create for the same resource with overlapping windows at
nearly the same time. Both read "no overlap" before either has committed, both insert, and the
resource ends up double-booked — the overlap check alone (`GetOverlappingAsync` then insert) is
not atomic against a second writer.

**The guard:** `UnitOfWork.ExecuteWithResourceLockAsync` wraps the whole
check-then-insert in a database transaction and takes an exclusive, transaction-scoped
`sp_getapplock` keyed on `Booking:{resourceId}` before running it. A second request for the
*same* resource blocks on the lock until the first transaction commits or rolls back, so the
overlap check it then runs sees the first booking. Requests for *different* resources don't
contend with each other at all. `BookingService.CreateBookingAsync` is the only caller.

Cancellation uses a complementary guard: `Booking.RowVersion` is a SQL Server `rowversion`
optimistic-concurrency token, so if two cancels (or a cancel racing something else) land on the
same row, EF Core's `SaveChangesAsync` throws `DbUpdateConcurrencyException` for the loser, which
the global exception handler turns into a `409`.

`tests/BookingManagement.IntegrationTests/ConcurrencyTests.cs` proves this against a real,
throwaway LocalDB database: it fires two concurrent `CreateBookingAsync` calls for the same
overlapping window via `Task.WhenAll` and asserts exactly one succeeds and the other throws
`OverlappingBookingException`.

**Tradeoffs:** `sp_getapplock` is simple, needs no extra infrastructure, and only serializes
writes for the *same* resource — but it's SQL-Server-specific and only works as long as there's
one database instance holding the lock. A fully sharded/multi-region setup would need a
distributed lock (Redis) or a single designated writer per resource instead.

## Assumptions the brief left open

- **Booking shape:** added `Id` (Guid), `Status` (Confirmed/Cancelled), `CreatedAtUtc`,
  `CancelledAtUtc`, and a `RowVersion` concurrency token beyond the four required fields.
- **Cancellation:** soft delete. Cancelled bookings are excluded from overlap checks and from
  the default retrieval list, but stay queryable via `includeCancelled=true` for history/audit
  purposes. Cancelling an already-cancelled booking is a `409`, not a silent no-op.
- **Retrieval:** paged (`page`/`pageSize`, default 1/20), sortable by `startUtc` (default),
  `endUtc`, or `createdAtUtc`, filterable by a `[from, to)` window using the same overlap logic as
  booking creation.
- **IDs:** `ResourceId` and `UserId` are opaque strings (max 200 chars) — no resource/user
  registry exists in this service.
- **Timezones:** the API only accepts/returns UTC. The frontend's `datetime-local` inputs are
  interpreted in the browser's local timezone and converted to UTC before hitting the API; the
  table always displays times labeled "(UTC)" to avoid ambiguity.
