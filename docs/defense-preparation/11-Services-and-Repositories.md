# Services, Repositories and Interfaces

All listed business services are registered **scoped** unless stated. `LocalMedicalDocumentStorage` is singleton; `NotificationDeliveryWorker` is hosted singleton and creates scopes; HttpClients come from `IHttpClientFactory`.

| Implementation | Contract / dependencies | Important methods and behavior |
|---|---|---|
| `AccountService` | `IAccountService`; UserManager, SignInManager, DbContext | register/login/logout/profile/update/change/reset/confirm/enable; Identity plus patient/doctor rules. |
| `AdminDoctorService` | `IAdminDoctorService`; UserManager, DbContext | list, create Identity+Doctor+default schedule, activate. |
| `DoctorService` | `IDoctorService`; DbContext | approved listing/detail and filtered/sorted/paged search. |
| `DoctorScheduleService` | `IDoctorScheduleService`; DbContext | read and atomically replace schedule/leave after validation and future-conflict checks. |
| `AvailabilityService` | `IAvailabilityService`; DbContext | enumerate fixed-duration future slots excluding leave/bookings. |
| `AppointmentService` | `IAppointmentService`; DbContext | list/detail/book/status/reschedule/cancel; creates invoice/history/notifications. |
| `BillingService` | `IBillingService`; DbContext | invoice reads and validated/idempotent payment recording. |
| `SpecializationService` | `ISpecializationService`; DbContext | CRUD with uniqueness, department existence and assigned-doctor protection. |
| `PatientService` | `IPatientService`; repository | DTO mapping and active/archive CRUD use cases. |
| `PatientRepository` | `IPatientRepository`; DbContext | active/archive/assigned queries, add/save. `Remove` exists but archive flow does not call it. |
| `MedicalRecordService` | `IMedicalRecordService`; DbContext, document storage | load/create one record per appointment, prescriptions, validate/save/open/delete documents. |
| `MedicalVisitReadService` | `IMedicalVisitReadService`; DbContext | patient history/detail and static DTO mapper. |
| `MedicalVisitWriteService` | `IMedicalVisitWriteService`; DbContext | validate patient/doctor/optional appointment and create visit. |
| `NotificationService` | `INotificationService`; DbContext | list, unread count, mark read, get/update preferences. |
| `NotificationDeliveryWorker` | BackgroundService; scope factory/logger | periodically loads undelivered notifications/preferences and records channel attempts. |
| `NotificationChannelSender` | `INotificationChannelSender`; account sender, HttpClient, config | HTML-encoded email and configured bearer-token SMS. |
| `ClinicSettingsService` | `IClinicSettingsService`; DbContext | load singleton defaults/update settings. |
| `AnalyticsService` | `IAnalyticsService`; DbContext | filtered aggregate counts/revenue/chart projections. |
| `BrevoAccountMessageSender` | `IAccountMessageSender`; named HttpClient/config | Brevo transactional email HTTP call and error handling. |
| `SmtpAccountMessageSender` | same; config/logger | SMTP delivery using configured server/credentials. |
| `HttpOnlinePaymentGateway` | `IOnlinePaymentGateway`; HttpClient/config | provider checkout and fixed-time HMAC webhook verification. |
| `MockOnlinePaymentGateway` | same | local checkout simulation; development-only behavior. |
| `LocalMedicalDocumentStorage` | `IMedicalDocumentStorage`; config/environment | generated storage keys, async file save/open/delete below configured root. |

## Key interfaces and locations

- Accounts: `src/ArabClinic.Application/Accounts/IAccountService.cs`, `IAccountMessageSender.cs`.
- Doctors: `Application/Doctors/DoctorDto.cs`, `IAdminDoctorService.cs`, `DoctorScheduleManagement.cs`.
- Appointments: `Application/Appointments/AppointmentDto.cs`, `AvailabilityDto.cs`.
- Billing: `Application/Invoices/InvoiceDto.cs`, `IOnlinePaymentGateway.cs`.
- Patients: `Application/Patients/IPatientService.cs`, `IPatientRepository.cs`.
- Medical records/visits: `Application/MedicalRecords/*.cs`.
- Notifications/settings/analytics/specializations: their corresponding Application folders.

## Private helpers with business significance

`BillingService.Map` calculates paid/remaining and maps payments. `MedicalVisitReadService.Map` centralizes projections. `AppointmentService` has in-method mapping/validation rather than helpers. Controller ownership helpers in MedicalRecords prevent cross-patient record access. `NotificationDeliveryWorker.Attempt` records Sent/Failed delivery logs. `ClinicTime` normalizes unspecified Cairo values to UTC and stored UTC back to local.

## Design observations

EF repositories are not universal; services use DbContext as query/unit-of-work. This reduces ceremony but couples application behavior to Infrastructure and makes isolated tests harder. Some cross-module rules are duplicated (schedules in AccountService and DoctorScheduleService). All async database paths accept CancellationToken except several Identity methods/interfaces, so request cancellation is only partially propagated.

