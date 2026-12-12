# Source Code Evidence and Reference Index

Line numbers refer to commit `8e8817e208314f740670ed363dbb120ab420f6c8` and may shift after edits.

| Module/workflow | Symbol | Path:line |
|---|---|---|
| Startup | top-level composition | `src/ArabClinic.Web/Program.cs:1` |
| Identity | `AccountService.RegisterAsync` | `src/ArabClinic.Infrastructure/Services/AccountService.cs:17` |
| Identity | `LoginAsync` / `UpdateProfileAsync` | same file:64 / :148 |
| Roles | `IdentityInitializer.SeedAsync` | `Infrastructure/Persistence/IdentityInitializer.cs:9` |
| Patient | `Patient.UpdateFullDetails/Archive/Restore` | `Domain/Patients/Patient.cs:54/:63/:69` |
| Patient | `PatientService` | `Application/Patients/PatientService.cs:5` |
| Repository | `PatientRepository.GetAssignedToDoctorAsync` | `Infrastructure/Persistence/Repositories/PatientRepository.cs:26` |
| Doctors | `AdminDoctorService.CreateAsync` | `Infrastructure/Services/AdminDoctorService.cs:28` |
| Search | `DoctorService.SearchAsync` | `Infrastructure/Services/DoctorService.cs:45` |
| Specialization | `SpecializationService` CRUD | `Infrastructure/Services/SpecializationService.cs:37-75` |
| Schedule | `DoctorScheduleService.UpdateAsync` | `Infrastructure/Services/DoctorScheduleService.cs:26` |
| Availability | `GetAvailableSlotsAsync` | `Infrastructure/Services/AvailabilityService.cs:14` |
| Booking | `BookAppointmentAsync` | `Infrastructure/Services/AppointmentService.cs:141` |
| State | `UpdateStatusAsync` | same file:289 |
| Reschedule | `RescheduleAsync` | same file:335 |
| Billing | `RecordPaymentAsync` | `Infrastructure/Services/BillingService.cs:72` |
| Gateway HMAC | `HttpOnlinePaymentGateway.VerifyWebhook` | `Infrastructure/Services/HttpOnlinePaymentGateway.cs:17` |
| EF model | `ArabClinicDbContext` | `Infrastructure/Persistence/ArabClinicDbContext.cs:14` |
| Constraints | configuration classes | `Infrastructure/Persistence/Configurations/MedicareConfigurations.cs:13` |
| MVC booking | `AppointmentsController.Create` | `Web/Controllers/AppointmentsController.cs:97` |
| Invoice HTTP | `InvoicesController` | `Web/Controllers/InvoicesController.cs:14` |

## Complex source excerpts

```csharp
// AvailabilityService.cs: slot blocking rule
var blocked = startUtc <= DateTime.UtcNow
    || doctor.DaysOff.Any(off => startUtc < off.EndDateTime && endUtc > off.StartDateTime)
    || booked.Any(item => startUtc < item.EndDateTime && endUtc > item.StartDateTime);
```

Intervals overlap only when each starts before the other ends; touching boundaries are allowed.

```csharp
// AppointmentService.cs: state transitions
var allowed = app.Status switch
{
    "Pending" => new[] { "Confirmed", "Rejected", "Cancelled" },
    "Scheduled" => new[] { "Confirmed", "Completed", "Rejected", "Cancelled" },
    "Confirmed" => new[] { "Completed", "Cancelled" },
    _ => Array.Empty<string>()
};
```

Terminal/unknown states receive an empty transition set.

```csharp
// BillingService.cs: idempotency
if (await dbContext.Payments.AnyAsync(p => p.TransactionReference == transactionReference, cancellationToken))
{
    var existingInvoiceId = await dbContext.Payments
        .Where(p => p.TransactionReference == transactionReference)
        .Select(p => p.InvoiceId).SingleAsync(cancellationToken);
    return existingInvoiceId == request.InvoiceId
        ? (true, null)
        : (false, "The transaction reference has already been used.");
}
```

The database's unique filtered index is the final duplicate-data defense; the service logic supplies retry semantics.

```csharp
// DoctorScheduleService.cs: preserve future appointments
var outsideNewHours = !schedule.Schedules.Any(item =>
    item.DayOfWeek == localStart.DayOfWeek &&
    localStart.TimeOfDay >= item.StartTime && localEnd.TimeOfDay <= item.EndTime);
if (outsideNewHours || coveredByLeave) return false;
```

## Search strategy for an instructor

Start with a controller action, follow its injected interface in Application, find its Infrastructure registration/implementation, inspect the Domain entities and EF configuration, then open the named test. `10-Controllers-Reference.md` and `11-Services-and-Repositories.md` are the symbol maps; module documents explain rules; this file anchors complex lines.

