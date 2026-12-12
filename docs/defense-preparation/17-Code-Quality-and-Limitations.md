# Code Quality and Limitations

## Strengths

- Clear four-project dependency boundaries, nullable references, async I/O and cancellation propagation.
- Provider abstractions for email/payment/storage; scoped DI and immutable DTO records.
- Ownership checks complement role checks in high-value modules.
- Scheduling handles multiple intervals, leave, time zones and existing appointments.
- Billing uses remaining-balance validation and DB-backed idempotency key uniqueness.
- Patient entity encapsulates invariants/archive behavior; migrations/configurations define relationships explicitly.
- CI validates formatting, warnings, tests, migrations and publish artifacts.

## Confirmed inconsistencies/debt

- Clean Architecture leakage: Web controllers and Infrastructure implementations directly use DbContext; Application use cases mostly live in Infrastructure.
- Repository abstraction exists only for Patient; this is not inherently wrong but should be described honestly.
- `AccountService` is oversized and duplicates schedule rules; its update path differs from `DoctorScheduleService`.
- Public Departments UI actually displays specializations, while real departments are admin operations.
- String statuses/methods have no enums/check constraints; comparisons are case-sensitive in places.
- Direct one-line `ReviewChange` action combines authorization, business logic, persistence and auditing.
- Stale deployment documentation contradicts current project/workflow.
- Notification mark-read contract lacks user ownership input.

## Consistency/race issues

- Appointment overlap query plus exact-start unique index does not atomically prevent all interval overlaps.
- Payment pre-check plus unique index prevents duplicate data but concurrent duplicate insert exception is not reconciled.
- Identity user/role/domain profile creation is not one explicit transaction; compensation is incomplete in doctor creation.
- No rowversion means last-save-wins for ordinary concurrent edits.

## Performance/scalability

Queries generally use `AsNoTracking` and projection/includes sensibly, but dashboard/admin direct queries and large `Include` graphs need production profiling. Patient search happens in memory after loading all active patients. Local files and in-process background polling do not scale cleanly across multiple instances. No caching, queue/outbox or pagination exists for every admin list.

## Recommended order

1. Fix notification ownership and add authorization tests.
2. Add SQL Server concurrency tests; use stronger booking serialization/slot model and catch idempotency unique conflicts.
3. Consolidate schedule updates behind one service.
4. Introduce typed status/value objects and DB checks.
5. Wrap identity+profile provisioning with robust transaction/compensation.
6. Correct deployment docs and add production observability/backups.
7. Move documents/background delivery to durable external storage/queue for scale.

