# Graduation Defense Questions and Answers

## Beginner

**What is ArabClinic?** A server-rendered clinic platform connecting Identity accounts, doctor discovery/schedules, appointments, clinical records, billing and notifications in one SQL-backed MVC application.

**Why MVC rather than a separate REST API?** The current product renders Razor pages and shares server-side validation/auth directly, reducing frontend/API complexity. A separate API would help independent mobile/SPA clients but adds contracts, CORS and token-auth concerns not currently required.

**Why SQL Server and EF Core?** Data is relational and consistency-heavy. EF supplies mappings, LINQ, tracking, migrations and Identity integration; SQL Server supports constraints/indexes and matches deployment. The tradeoff is ORM/query/concurrency knowledge.

**Why DTOs and ViewModels?** DTOs isolate services from tracked entities; ViewModels represent form/display needs and validation. This reduces over-posting and layer coupling.

**Why async?** Database/network/file operations wait on I/O; async releases request threads to serve other traffic.

## Intermediate

**Is this strict Clean Architecture?** No. Dependency projects point inward correctly, but Infrastructure contains most use cases and some Web controllers access DbContext directly. It is layered/Clean-inspired.

**Why interfaces and DI?** Controllers depend on capabilities, while DI selects implementations and lifetimes. Mock/HTTP gateways demonstrate replaceability.

**How is authorization enforced?** Cookie authentication constructs the user; role attributes gate broad actions; controllers compare claims with entity patient/doctor IDs for ownership.

**How is availability calculated?** Matching Cairo weekday intervals are sliced by the doctor's fixed duration; past slots, UTC-overlapping leave and active appointments are removed.

**How is double booking prevented?** Application overlap query, exact-start filtered unique index, and caught `DbUpdateException`. It is strong for identical starts, not a complete atomic interval exclusion.

**How are duplicate payments prevented?** Same transaction reference is idempotent for one invoice, rejected across invoices, and unique in SQL. Concurrent duplicate requests can still produce an unhandled uniqueness exception for one caller.

## Advanced/challenging

**What happens when a doctor changes schedule around an existing appointment?** `DoctorScheduleService` loads future active appointments and rejects a proposed schedule/leave that invalidates any. The Account profile update path does not perform this check—an inconsistency.

**What is the appointment state machine?** Pending can confirm/reject/cancel; Scheduled can confirm/complete/reject/cancel; Confirmed can complete/cancel; terminal states have no transitions. Booking creates Scheduled.

**Does SaveChanges make the overlap check atomic?** No. SaveChanges transacts its writes, but the earlier read is outside a serializable range lock. The unique index only covers equal starts.

**How would you improve booking?** Model discrete unique slots or execute a serializable transaction/locking strategy with a DB constraint/procedure, then retry/reconcile conflicts.

**How secure are passwords?** Identity validates then stores salted hashes. App code never hashes manually—which is correct because Identity owns algorithm/version upgrades.

**Why no generic repository?** EF DbContext already offers unit-of-work/repository-like facilities. A feature-specific repository helps Patient domain isolation; a generic wrapper could hide useful EF query capabilities without adding value.

**What would you improve first?** Resource authorization tests/notification ownership, concurrency correctness, duplicated schedule logic, typed statuses, transactional provisioning, durable external storage/queue and production observability.

**Which features are environment-dependent?** Real Brevo/SMTP/SMS/payment delivery, production DB/storage and Somee deployment require secrets/accounts; source implementation is not proof of successful live operation.

**Why is email confirmation checked after sign-in?** Clinic settings are database-dynamic, while Identity options are configured at startup. Service signs in, reads the setting and signs out unconfirmed users. A custom sign-in policy could make this cleaner.

**What does cancellation do financially?** Allowed appointment transition records history/notification and marks a nonpaid invoice Cancelled; paid invoices are not automatically refunded—refunds are not implemented.

