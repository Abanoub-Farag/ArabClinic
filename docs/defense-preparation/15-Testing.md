# Testing

## Executed result

Command run on 2026-12-11 from repository root:

```text
dotnet test ArabClinic.sln --configuration Release --no-restore
Passed: 77, Failed: 0, Skipped: 0, Total: 77, Duration: 4 s
```

This is a locally verified result for commit `8e8817e...`; it is not evidence of production behavior.

## Stack and files

xUnit 2.9.2, .NET Test SDK 17.12, EF InMemory 9.0.8, `Microsoft.AspNetCore.Mvc.Testing`/`WebApplicationFactory` 9.0.8 and coverlet collector 6.0.2.

- `Domain/Patients/PatientTests.cs`: valid construction, empty-name rejection, valid update, failed-update nonmutation, restore state.
- `Application/Patients/PatientServiceTests.cs`: service CRUD/mapping/not-found/archive behavior using a test repository.
- `Infrastructure/Patients/PatientRepositoryTests.cs`: active/archive/assigned queries with isolated InMemory DbContexts.
- `Application/Appointments/AppointmentServiceTests.cs`: booking/status/reschedule business scenarios with seeded EF data.
- `Infrastructure/AvailabilityServiceTests.cs`: slots from every same-day interval.
- `Infrastructure/DoctorScheduleServiceTests.cs`: selected-doctor persistence, overlap/leave rejection without mutation, Cairo/UTC leave round-trip.
- `Infrastructure/AccountProfileServiceTests.cs`: patient/doctor profile reads/updates and validation/change requests.
- `Infrastructure/BillingServiceTests.cs`: provider retry idempotency, cross-invoice reference rejection, cancelled-invoice rejection.
- `Infrastructure/BrevoAccountMessageSenderTests.cs`: configuration/request/error behavior with fake HTTP handler.
- `Infrastructure/MedicalVisitServiceTests.cs`: visit creation/read validation and mapping.
- `Application/Analytics/AnalyticsExportTests.cs`: spreadsheet/report output expectations.
- `Integration/RouteTests.cs`: WebApplicationFactory route/status/static/health behavior under test configuration.

Tests follow Arrange (fresh options/entities/fakes), Act (method call), Assert (xUnit equality/throws/collection/state). InMemory tests are fast and isolated by unique database names, but do not reproduce SQL Server filtered indexes, transactions, collation or concurrency.

## Missing high-value scenarios

Full Identity registration/login/lockout/confirmation/reset; controller ownership/IDOR matrix; simultaneous booking and payment races against SQL Server; webhook invalid/replay payloads; file traversal/malware/content tests; notification ownership and worker retry; migration test on SQL Server; department/specialization/doctor services; deployment smoke test with real Somee/providers. Coverage is collected in CI but no threshold is enforced.

## Test-method inventory

The principal `[Fact]`/`[Theory]` methods are:

- Patient domain: `ConstructorWithValidValuesCreatesPatient`, `ConstructorWithEmptyNameThrows`, `UpdateDetailsWithValidValuesUpdatesPatient`, `UpdateDetailsWithEmptyNameThrowsWithoutChangingPatient`, `RestoreClearsArchiveStateAndTimestamp`.
- Patient application: `CreateAddsPatientAndReturnsUniqueId`, both GetById cases, assigned mapping, both Update/Delete cases, both Restore cases, and `CreateRejectsInvalidName`.
- Appointment: invalid end, overlap prevention, day-off rejection, second-interval acceptance, reschedule success, and automatic invoice creation.
- Schedule/availability: `ReturnsSlotsFromEveryWorkingIntervalOnTheSameDay`; persistence isolation; invalid overlap/leave rejection; Cairo/UTC round-trip.
- Billing: `ProviderRetryWithSameReferenceIsIdempotent`, `TransactionReferenceCannotBeReusedForAnotherInvoice`, `CancelledInvoiceRejectsPayment`.
- Account: change-password success/wrong-current/policy rejection, reset token, confirmation token, patient profile retrieval/synchronization, role-payload rejection, duplicate-email rollback, doctor schedule/practice replacement.
- Routes: authentication/role redirects, existing-route success theory, Arabic RTL, calendar auth and analytics Admin restriction.
- Brevo: successful transactional request, missing configuration, provider failure translation.
- Medical visits: standalone history, matching appointment, mismatched patient/doctor rejection.
- Analytics: PDF structure, OpenXML workbook theory and dashboard filter forwarding.

