# ArabClinic Project Overview

> Evidence baseline: repository commit `8e8817e208314f740670ed363dbb120ab420f6c8`; working tree was clean before this documentation was generated on 2026-12-11.

ArabClinic is a server-rendered ASP.NET Core MVC clinic-management system. It joins public doctor discovery with authenticated patient, doctor, and administrator workflows. Its core business chain is: account/profile → doctor schedule → availability → appointment → medical record/visit → invoice/payment → notification/reporting.

## Roles and capabilities

| Role | Actual capabilities |
|---|---|
| Patient | Register, authenticate, edit own profile, browse doctors, request slots, book/view/reschedule/cancel owned appointments (24-hour UI/controller rule), view owned records and invoices, pay through configured gateway, manage notifications. |
| Doctor | Authenticate, edit permitted profile fields, submit fee/specialization changes for approval, maintain schedule/days off, see own appointments and assigned patients, change appointment state, create clinical visits/records. |
| Admin | Create/activate doctors, reset passwords, manage patients/departments/specializations/settings, book appointments, record payments, review change requests, view audit/contact/analytics data. |

Roles are constants in `src/ArabClinic.Domain/Users/ClinicRoles.cs`; enforcement combines `[Authorize(Roles=...)]` with resource ownership checks in controllers.

## Implemented feature map

- Identity registration/login/logout, roles, email confirmation, reset/change password, lockout, cookie authentication.
- Doctor, specialization, department and patient management; patient archive/restore.
- Working intervals, days off, Cairo/UTC conversion and generated appointment slots.
- Booking, rescheduling, cancellation, status history, role-scoped calendar/listing and double-booking checks.
- Medical visits, one appointment medical record, prescriptions and local document storage.
- Automatic invoice creation, manual payment, mock/HTTP checkout, signed webhook and transaction-reference idempotency.
- Notifications, preferences and background email/SMS delivery.
- Dashboard, analytics, XLSX/PDF-like export/print, clinic settings, contact inbox and audit viewer.
- Localization (`en-US`, `ar-EG`), readiness/liveness health checks, Docker, SQL Server and GitHub Actions/Somee deployment.

## Technology stack

- .NET SDK/target: 9.0 (`global.json` pins 9.0.317; all projects target `net9.0`).
- ASP.NET Core MVC, Razor Views, Identity and cookie authentication.
- EF Core 9.0.8 with SQL Server; InMemory provider for tests/local test hosting.
- xUnit 2.9.2, `Microsoft.AspNetCore.Mvc.Testing` 9.0.8 and coverlet 6.0.2.
- ClosedXML 0.105.0 for spreadsheet export.
- SQL Server 2022 container, multi-stage .NET 9 Docker image, GitHub Actions and FTP/FTPS Somee deployment.
- Brevo HTTP email or SMTP; generic HTTP SMS adapter; generic HTTP payment adapter or mock provider.

## External adapters

`BrevoAccountMessageSender`, `SmtpAccountMessageSender`, `NotificationChannelSender`, `HttpOnlinePaymentGateway`, `MockOnlinePaymentGateway`, and `LocalMedicalDocumentStorage` are selected/configured through DI and configuration. Real delivery/payment works only when provider endpoints and credentials are supplied; documentation never records those values.

## Implemented versus partial/missing

Implemented means source and persistence paths exist; it does not mean a live provider was verified. Real email/SMS/payment and Somee deployment are environment-dependent. Department management bypasses a service/repository and has no delete action. Doctor management has create/list/activate, not a conventional full CRUD. Audit rows are produced by middleware and selected workflows, not every data mutation. There is no distributed cache, queue, rate limiter, explicit database transaction spanning Identity plus domain writes, row-version concurrency token, or database exclusion constraint for arbitrary overlapping appointments. There is no server-side session state registration; "session" is the encrypted Identity authentication cookie.

## Current limitations

- Several services and admin controllers access `ArabClinicDbContext` directly, so Clean Architecture is pragmatic rather than strict.
- Statuses and payment methods are strings rather than constrained enums.
- Slot conflict protection has an application overlap query plus a unique `(DoctorId, StartDateTime)` index; different-start overlaps remain vulnerable to a narrow race.
- Payment idempotency has a unique reference index, but concurrent inserts can raise `DbUpdateException` because `RecordPaymentAsync` does not catch/reconcile it.
- Local medical documents require durable shared storage for multi-instance deployment.
- `docs/DEPLOYMENT.md` is stale: it names `ArabClinic.Api` and `.github/workflows/deploy.yml`; actual code uses `ArabClinic.Web` and `.github/workflows/pipeline.yml`.

