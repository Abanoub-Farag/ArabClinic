# Appointment Management

## Booking lifecycle

`AppointmentsController.Create` is Patient/Admin-only. It validates the ViewModel, derives the patient from the authenticated claim (Admin chooses one), converts Cairo input to UTC, and calls `AppointmentService.BookAppointmentAsync`. The service verifies future time, approved doctor, duration, leave, working hours, active patient and overlap. It creates Appointment, initial status history, Invoice at consultation fee, patient/doctor Notifications, then saves. The controller redirects to owned Details.

## State machine

```mermaid
stateDiagram-v2
  [*] --> Scheduled: booking
  Pending --> Confirmed
  Pending --> Rejected
  Pending --> Cancelled
  Scheduled --> Confirmed
  Scheduled --> Completed
  Scheduled --> Rejected
  Scheduled --> Cancelled
  Confirmed --> Completed
  Confirmed --> Cancelled
  Completed --> [*]
  Rejected --> [*]
  Cancelled --> [*]
```

The service supports `Pending` although booking creates `Scheduled`. Controller `ChangeStatus` only accepts Confirmed/Rejected; `Complete` and `Cancel` have dedicated actions. Every accepted change adds history and a notification. Cancellation/rejection cancels an unpaid invoice.

## Scenarios

- Unavailable selection: service returns a business error; controller adds ModelState error and redisplays.
- Same-slot concurrent patients: both may pass the read check; the filtered unique start index allows only one exact-start insert and `BookAppointmentAsync` catches `DbUpdateException`. Different-start overlapping intervals are not fully protected at DB level.
- Doctor schedule modification: `DoctorScheduleService` rejects changes invalidating future active appointments; profile update path is weaker.
- Reschedule: ownership/status/controller 24-hour rules, then service repeats future/doctor/schedule/leave/overlap checks excluding current ID; history records same status and notifications record old/new time.
- Cancel: Patient must own and be >24 hours away; Doctor must own; Admin allowed. Service enforces state transition.
- Unauthorized details: controller returns `Forbid` after loading and checking admin/doctor/patient ownership.

## Retrieval

`GetAllAsync` filters by status/doctor/patient and projects related patient, doctor, specialization, record and invoice. Controller derives filters from role. `GetByIdAsync` loads status history, record/prescriptions/documents and invoice/payments into a details DTO. Calendar uses the same role-scoped query rather than a separate API.

## Weaknesses

String statuses can drift; the filtered index excludes only `Cancelled`, while application overlap also excludes `Rejected`. The initial end-time request is validated but then ignored in favor of doctor duration. Guest-patient creation code exists in the service, but current authenticated controller always supplies a patient ID.

