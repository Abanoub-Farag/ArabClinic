# End-to-End Workflows

## Identity workflows

1. **Patient registration:** GET/POST `AccountController.Register` → ViewModel validation → `AccountService.RegisterAsync` → Identity user/password hash → Patient role → Patient row → optional confirmation token/email → confirmation page. Failure returns Identity/domain errors; email requirement comes from ClinicSettings.
2. **Login:** POST Login → ModelState → `PasswordSignInAsync` with lockout → dynamic confirmation check → local return URL or Dashboard. Invalid/locked/unconfirmed returns generic error.
3. **Email confirmation:** registration or authorized resend generates token; email link calls `ConfirmEmail`; Identity validates token and sets `EmailConfirmed`.
4. **Password recovery:** neutral Forgot response → optional token/mail → Reset POST → Identity password validator/hash/token check. Unknown/unconfirmed accounts do not reveal existence.
5. **Admin creates doctor:** Admin controller → ViewModel → `AdminDoctorService.CreateAsync` → user, Doctor role, Doctor and default schedule → redirect/list.

## Management workflows

6. **Departments/specializations:** Admin Operations direct-EF department create/update; SpecializationsController → service CRUD and relationship validation.
7. **Patients:** Admin controller → service → repository → entity. Delete archives and locks account; Restore reverses both.
8. **Doctor profile:** Account Profile POST validates; location/schedule apply immediately; fee/specialization becomes pending request; Admin review applies/rejects and audits.
9–10. **Working hours/day off:** Doctor Schedule POST → ViewModel validation → ScheduleService → future-appointment compatibility → replace rows.
11. **Browse doctors:** public Doctors Index → `DoctorService.SearchAsync` → EF filters/sort/page → ViewModel/view.

## Booking sequence

```mermaid
sequenceDiagram
  actor Patient
  participant AC as AppointmentsController
  participant AV as AvailabilityService
  participant AS as AppointmentService
  participant DB as SQL Server
  Patient->>AC: GET AvailableSlots(doctor,date)
  AC->>AV: GetAvailableSlotsAsync
  AV->>DB: schedules + leave + bookings
  AV-->>Patient: JSON slots
  Patient->>AC: POST Create(model + antiforgery)
  AC->>AS: BookAppointmentAsync
  AS->>DB: validate doctor/patient/conflict
  AS->>DB: INSERT appointment/history/invoice/notifications
  AS-->>AC: appointment ID
  AC-->>Patient: 302 Details
```

12. Availability follows the algorithm in `07-Scheduling-and-Availability.md`.
13. Booking creates four related business records in one EF save.
14. Doctor Index/Calendar supplies `doctorId` from claims, not request data.
15. Reschedule repeats constraints and excludes the current appointment from overlap.
16. Cancel checks ownership and Patient 24-hour policy; service transition cancels unpaid invoice.
17. Confirm/reject/complete use specific role-guarded actions and status history.

## Billing sequence

```mermaid
sequenceDiagram
  actor User
  participant IC as InvoicesController
  participant PG as IOnlinePaymentGateway
  participant BS as BillingService
  participant DB as SQL Server
  User->>IC: POST Checkout(invoice)
  IC->>BS: Get invoice / ownership / remaining
  IC->>PG: CreateCheckoutAsync
  PG-->>User: redirect provider or mock URL
  PG->>IC: POST Webhook + signature
  IC->>PG: VerifyWebhook
  IC->>BS: RecordPaymentAsync(reference)
  BS->>DB: unique-reference check + payment + status + notification
```

18. Invoice creation occurs inside appointment booking.
19. Admin manual transaction calls `Pay`; validation failures return TempData and redirect.
20. Mock checkout is implemented and selected in Development; real HTTP checkout is implemented but live success cannot be verified without provider configuration.

## Other implemented workflows

ClinicalStaff can create visits/records/prescriptions after ownership/appointment checks and attach bounded documents. Notification worker attempts enabled channels and records delivery logs. Contact form stores submissions; Admin updates their state. Analytics aggregates EF data and exports spreadsheets. Unsupported claims must not be made: there is no REST API for the main app, no insurance adjudication/refund flow, no MFA, and no real-time SignalR notification.

