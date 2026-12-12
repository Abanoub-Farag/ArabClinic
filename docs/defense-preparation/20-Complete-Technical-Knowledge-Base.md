# ArabClinic Complete Technical Knowledge Base

> Standalone teaching document. Evidence: commit `8e8817e208314f740670ed363dbb120ab420f6c8`, inspected 2026-12-11. The working tree was clean before documentation generation. Existing tests were executed: 77 passed, 0 failed, 0 skipped.

## 1. System purpose and scope

ArabClinic is a .NET 9 server-rendered ASP.NET Core MVC clinic platform. Public visitors browse departments/specializations and doctors. Patients create Identity accounts, maintain profiles, inspect fixed-duration availability, book and manage appointments, view clinical/billing data and initiate payment. Doctors maintain working hours and leave, see their appointments/assigned patients and create clinical data. Administrators provision doctors, manage master data/patients/settings, review doctor changes, record payments and inspect analytics, audit and contacts.

The core business graph is:

```text
Identity User ─┬─ Patient ─ Appointment ─ MedicalRecord/MedicalVisit
               └─ Doctor  ─ Appointment ─ Invoice ─ Payment
                    │
                    ├─ Specialization ─ Department
                    ├─ DoctorSchedule
                    └─ DoctorDayOff
```

Notifications are created by booking/status/payment workflows; a background worker attempts configured email/SMS delivery. Real providers and production hosting require external credentials and therefore cannot be verified from source alone.

## 2. Relevant repository

```text
ArabClinic.sln
Directory.Build.props                 deterministic/latest analysis; CI warnings as errors
global.json                           .NET SDK 9.0.317
Dockerfile / compose.yaml             .NET 9 + SQL Server 2022
.github/workflows/pipeline.yml        build/test/publish/Somee deploy
.github/dependabot.yml                weekly NuGet/actions/docker updates
src/
  ArabClinic.Domain/
    Users/                             ApplicationUser, ClinicRoles
    Patients/                          Patient
    Doctors/                           Doctor, DoctorSchedule, DoctorDayOff
    Specializations/                   Specialization
    Appointments/                      Appointment, AppointmentStatusHistory
    MedicalRecords/                    visits, records, prescriptions, documents
    Invoices/                          Invoice, Payment
    Notifications/                     notification, preferences, delivery logs
    Common/                            Entity, ClinicSettings, operational entities
  ArabClinic.Application/
    Accounts, Doctors, Patients, Appointments, Invoices,
    MedicalRecords, Notifications, Analytics, ClinicSettings, Specializations
  ArabClinic.Infrastructure/
    Persistence/                       DbContext, configurations, migrations, seeders, repository
    Services/                          use cases and external adapters
  ArabClinic.Web/
    Program.cs                         composition and middleware
    Controllers/                       MVC/API endpoints
    Models/                            form/display ViewModels
    Views/                             Razor UI
    wwwroot/                           first-party and vendor static assets
tests/ArabClinic.UnitTests/            xUnit domain/application/infrastructure/integration tests
docs/DEPLOYMENT.md                     stale legacy deployment guide
```

Project dependencies are Domain ← Application ← Infrastructure, while Web references Application+Infrastructure and composes them. Packages: Identity Stores 9.0.8 in Domain; Identity EF, EF Design/InMemory/SQL Server 9.0.8 in Infrastructure; ClosedXML 0.105 in Web; xUnit, test SDK, WebApplicationFactory, EF InMemory and coverlet in tests. All projects target `net9.0`, enable nullable references and implicit usings.

## 3. Architecture

The architecture is Clean-inspired/layered, not perfectly strict. Domain contains entities/rules and knows no application project. Application contains contracts/DTOs and PatientService. Infrastructure implements almost every interface using EF/Identity/providers. Web handles HTTP, model binding, role/ownership checks and Razor responses.

```mermaid
flowchart LR
  Browser --> Web
  Web --> Application
  Web --> Infrastructure
  Infrastructure --> Application
  Infrastructure --> Domain
  Application --> Domain
  Infrastructure --> SQL[(SQL Server)]
  Infrastructure --> Providers[Email/SMS/Payment/Files]
```

DI maps interfaces to scoped services in `Infrastructure/DependencyInjection.cs`; LocalMedicalDocumentStorage is singleton; NotificationDeliveryWorker is hosted. MVC gives presentation separation. DTO records stop tracked entities leaking. ViewModels protect form shape and add validation. Repository Pattern exists completely only for Patient; other services use DbContext directly. Several Web controllers inject DbContext, and most use cases live in Infrastructure, so describing this as textbook Clean Architecture would be inaccurate.

## 4. Startup and requests

`Program.cs` creates the builder, optionally persists Data Protection keys, registers Application/Infrastructure, Identity, cookie settings, MVC and localization. Identity requires length 8, digit, uppercase, unique email and locks after five failures. Dynamic clinic settings control email confirmation in AccountService. Cookie redirects are `/Account/Login` and `/Account/AccessDenied`; sliding expiration is enabled; security stamp revalidation is one minute.

Startup resolves DbContext, calls `MigrateAsync` for relational databases (or EnsureCreated for InMemory), seeds clinic data, then roles/admin. Middleware order is production exception handler/HSTS → HTTPS → static files → routing → localization → authentication → authorization → audit middleware → health/controller endpoints. Authentication must precede authorization. No server-side session middleware exists; Identity uses encrypted cookies.

A form request is model-bound and validated, a controller enforces role/ownership, calls an interface, Infrastructure runs EF LINQ/updates, SQL Server returns/persists, and the controller renders or redirects. Health: `/health/live` no dependencies; `/health/ready` database; `/health` all checks.

## 5. Database model

`ArabClinicDbContext : IdentityDbContext<ApplicationUser>` combines Identity and clinic data. Configurations are discovered from the Infrastructure assembly. Key relationships:

- ApplicationUser 1:0..1 Doctor through shared string key, cascade; User 1:0..1 Patient through nullable UserId, set null.
- Department 1:M optional Specialization (set null); Specialization 1:M Doctor (restrict).
- Doctor 1:M schedules/days off (cascade) and appointments (restrict).
- Patient 1:M appointments (restrict).
- Appointment 1:M status histories, 1:0..1 MedicalRecord and Invoice (dependent cascade), optional unique MedicalVisit.
- MedicalRecord 1:M prescriptions/documents; Prescription 1:M items.
- Invoice 1:M Payments; transaction reference has unique filtered index.
- User 1:M Notifications; Notification 1:M DeliveryLogs; User 1:0..1 preferences.

Important constraints: unique user email, department/specialization names, appointment `(DoctorId,StartDateTime)` filtered to non-Cancelled, unique AppointmentId for record/invoice/visit, unique non-null payment reference. Decimal money is `(18,2)`. Delete behaviors are explicit. Patient IDs are never DB-generated. Patient archive is soft delete. Most status/default values exist in C# and are strings, not DB check constraints.

EF translates LINQ to parameterized SQL, tracks non-`AsNoTracking` entities, and writes changes with `SaveChangesAsync`. A SaveChanges call uses a provider transaction for its writes, but preceding validation reads are not automatically serializable. Migrations version schema and snapshot represents EF's comparison model. There are no rowversion tokens.

## 6. Authentication and authorization

Registration validates a Web ViewModel, then AccountService uses UserManager to create a salted password hash, assigns Patient role, creates the Patient profile, and optionally sends an Identity confirmation token. Login uses `PasswordSignInAsync(... lockoutOnFailure:true)` and rejects a successful password when dynamic confirmation is required but missing. Logout removes the cookie.

Forgot-password returns a neutral page to avoid enumeration. Identity creates/validates reset/confirmation tokens. Admin password reset updates security stamp, invalidating cookies. Patient archive locks the linked account indefinitely and restore unlocks it. Profiles combine Identity with role-specific data. Doctor fee/specialization changes become pending requests; schedule/location can update immediately.

Authorization has three layers: authenticated cookie, role attributes, and row ownership. For example appointment details allow Admin, the matching DoctorId, or matching PatientId. Form POSTs use anti-forgery. Anonymous payment webhook ignores anti-forgery but authenticates HMAC. Limitations: no MFA/OAuth/rate limiter; cookie hardening is mostly framework defaults; Identity+profile provisioning lacks one explicit transaction.

## 7. Doctors/departments/patients

AdminDoctorService creates an Identity doctor, role, Doctor row and Sunday–Thursday 09:00–17:00 schedule. Activation changes `IsApproved`, not account lockout. DoctorService returns approved doctors and supports search/filter/sort/page. SpecializationService validates name uniqueness/department existence and refuses deletion while doctors exist.

Department and Specialization are different. Department is organizational and owns optional specializations; doctor references specialization. Public DepartmentsController displays specializations under a department label; actual Department CRUD is direct EF in Admin Operations and supports list/create/update but not delete.

Patient is the strongest domain entity: private setters, constructor/update validation, Archive/Restore. Patient flow is Controller → IPatientService → PatientService → IPatientRepository → PatientRepository. Admin creates/edits/archives/restores; Doctor sees only patients linked by appointments; Patient sees own details and edits via Account profile. Archive is not physical delete and is paired with account lock.

## 8. Scheduling and availability

DoctorSchedule stores weekday/local start/end; DoctorDayOff stores UTC ranges. ClinicTime converts unspecified Cairo local values to UTC and stored UTC back to Cairo.

ScheduleService rejects invalid day/times, end≤start, same-day overlaps, invalid leave and long reasons. It checks every future active appointment: each must remain inside a proposed working interval and outside proposed leave. Success replaces schedule/leave collections in one save.

Availability loads an approved doctor, selects all intervals matching requested weekday, loads active appointments within Cairo day boundaries, chooses allowed duration (15/20/30/45/60; fallback 30), walks every interval by duration, converts candidates to UTC and removes past, leave-overlapping and appointment-overlapping slots. Overlap is `start < otherEnd && end > otherStart`, so adjacent boundaries are allowed. Multiple daily periods work; overnight intervals, capacity >1, buffers and per-date overrides do not.

Account profile duplicates schedule modification without the future-appointment compatibility check—confirmed inconsistent behavior.

## 9. Appointment lifecycle

Patient/Admin chooses a returned slot. Controller binds, validates, resolves patient claim/selection and converts Cairo to UTC. AppointmentService verifies future, approved doctor, duration, days off, working hours, active patient and overlap. It creates Appointment (`Scheduled`), StatusHistory, `Unpaid` Invoice at fee and two Notifications in one SaveChanges.

Allowed transitions:

```mermaid
stateDiagram-v2
  [*] --> Scheduled
  Pending --> Confirmed
  Pending --> Rejected
  Pending --> Cancelled
  Scheduled --> Confirmed
  Scheduled --> Completed
  Scheduled --> Rejected
  Scheduled --> Cancelled
  Confirmed --> Completed
  Confirmed --> Cancelled
```

Reschedule rejects terminal states, repeats future/schedule/leave/overlap checks (excluding itself), records history and notifies. Patient controller applies a 24-hour cancellation/reschedule rule; Doctor ownership and Admin privileges are checked. Cancellation/rejection cancels an invoice only when not Paid.

Double-booking protection is an application overlap query, unique exact-start index and caught `DbUpdateException`. Two exact-start inserts result in one friendly conflict; two differently-starting overlapping intervals can race because SQL has no interval exclusion constraint.

## 10. Billing/payments

There is no Transaction entity. Invoice contains total/status/time and Payments. BillingService rejects nonpositive, missing/cancelled invoice, overpayment and cross-invoice reference reuse. It adds Completed payment, updates Paid/PartiallyPaid and notifies.

Reference idempotency treats a repeated reference on the same invoice as success and rejects another invoice; a unique filtered SQL index prevents duplicate rows. Concurrent requests can both pass pre-check; the loser gets an uncaught uniqueness exception, so storage is safe but caller behavior is imperfect.

Admin can manually pay. Authenticated owners/Admin initiate checkout. Development uses Mock gateway. HTTP gateway needs endpoint/API key/webhook secret, submits checkout and verifies SHA-256 HMAC in constant time. Anonymous webhook is signature-protected. Source proves adapter code, not a verified real provider. Refunds, disputes, insurance and currency reconciliation are not implemented.

## 11. Other modules/controllers

MedicalRecordsController and record/visit services support visits, one record per appointment, prescriptions and bounded local documents with ClinicalStaff roles and resource access checks. NotificationService lists/read/preferences; hosted worker sends enabled channels and records outcomes. AnalyticsService supplies Admin metrics/exports. ClinicSettings manages singleton configuration. Dashboard uses role-specific direct EF queries. Home stores contacts. Operations lists contacts/audit/departments. Culture writes a safe localization cookie. EmailDiagnostics is an Admin-only JSON endpoint.

All conventional MVC URLs are `/{controller}/{action}/{id?}`. Email diagnostics is `POST /api/admin/email/test`. High-value POSTs use anti-forgery; webhook is the designed exception.

## 12. Security assessment

Confirmed protections: Identity hashing/policy/lockout/tokens; cookie auth; role+ownership; antiforgery; Razor encoding; EF parameterization; input lengths/ranges; HTTPS/HSTS; user-secrets/environment/GitHub secrets; payment HMAC/reference uniqueness; local return URL checks.

Confirmed concerns: Notification mark-read service takes only notification ID and needs ownership assurance; no MFA/rate limit/CSP; permissive AllowedHosts; alternate schedule path; exact-start-only DB booking uniqueness; concurrent payment conflict handling; local file durability/scanning; string statuses; direct DbContext validation inconsistency. Do not confuse CSRF token with webhook authentication or role check with resource ownership.

## 13. Testing

xUnit tests cover Patient domain/service/repository, appointment service, availability, schedule, account profiles, Brevo adapter, billing idempotency, medical visits, analytics export and WebApplicationFactory routes. EF InMemory makes tests fast but does not reproduce SQL Server indexes/concurrency/collation. Actual run: 77/77 passed. Missing priorities: full Identity flows, ownership matrix, SQL Server races, webhook replay/signature, documents, notifications, doctor/department services and live deployment/provider tests.

## 14. Deployment

GitHub Actions restores locked packages, formats, Release-builds, tests+coverage, checks EF model, publishes `ArabClinic.Web`, validates and uploads artifact; main/manual deployment builds production config from secrets, uploads via FTP/FTPS with IIS offline marker and verifies health/static resources. Docker runs non-root .NET 9 and persists keys/documents; Compose supplies SQL Server 2022.

`Program.cs` automatically migrates on relational startup. `docs/DEPLOYMENT.md` is stale because it names `ArabClinic.Api` and a nonexistent deploy workflow; actual authority is `.github/workflows/pipeline.yml` and `ArabClinic.Web`.

## 15. Quality conclusions and defense points

Strong points: sensible boundaries, provider abstractions, clear DTO/ViewModel separation, robust schedule rules, role/ownership checks, archive behavior, idempotency constraint and serious CI. Limitations: pragmatic rather than pure Clean Architecture, mixed direct EF/repository approaches, duplicate schedule logic, mutable/string-heavy domain, races, local infrastructure and gaps in security/concurrency tests.

When asked “what would you improve,” prioritize notification ownership, SQL-backed concurrency tests/atomic slot design, reconciliation of duplicate payment exceptions, one schedule update path, typed statuses/check constraints, transactional provisioning, durable file/queue infrastructure, monitoring/backups and corrected deployment documentation.

## 16. Teaching/reference map

- Startup: `src/ArabClinic.Web/Program.cs`
- Domain: `src/ArabClinic.Domain/**`
- Contracts/DTOs: `src/ArabClinic.Application/**`
- EF: `Infrastructure/Persistence/ArabClinicDbContext.cs` and `Configurations/*.cs`
- Identity: `Infrastructure/Services/AccountService.cs`, `Persistence/IdentityInitializer.cs`
- Scheduling: `DoctorScheduleService.cs`, `AvailabilityService.cs`, `ClinicTime.cs`
- Booking: `AppointmentService.cs`, `AppointmentsController.cs`
- Billing: `BillingService.cs`, gateways, `InvoicesController.cs`
- Complete action/service indices: companion documents `10` and `11`; workflow diagrams: `12`; code evidence: `19`.

The correct way to explain a workflow is Controller/action → authorization/model validation → Application interface/DTO → Infrastructure implementation → EF entities/configuration → database effects → response/failure → tests and limitations. Never claim an unverified live integration or a protection stronger than the source implements.

