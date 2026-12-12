# Architecture

## Actual dependency structure

```mermaid
flowchart TB
  Browser --> Web[ArabClinic.Web\nMVC + composition root]
  Web --> Application[ArabClinic.Application\ncontracts, DTOs, patient use cases]
  Web --> Infrastructure[ArabClinic.Infrastructure\nEF Core + adapters]
  Infrastructure --> Application
  Infrastructure --> Domain[ArabClinic.Domain\nentities + Identity user]
  Application --> Domain
  Infrastructure --> SQL[(SQL Server)]
  Infrastructure --> External[Email / SMS / Payment / Files]
```

Project references prove these arrows: Application references Domain; Infrastructure references Application and Domain; Web references Application and Infrastructure; Domain has no project reference. This prevents Domain from depending on MVC or EF Core, although Domain references `Microsoft.Extensions.Identity.Stores` because `ApplicationUser` derives from Identity's user type.

## Layer responsibilities

- **Domain** (`src/ArabClinic.Domain`): entities, navigation models and entity-owned rules. The strongest aggregate behavior is `Patient`: private setters plus `UpdateFullDetails`, `Archive`, and `Restore`. Many other entities are anemic mutable models.
- **Application** (`src/ArabClinic.Application`): service interfaces, gateway/storage contracts, DTO records and `PatientService`. Most use-case implementations are actually in Infrastructure.
- **Infrastructure** (`src/ArabClinic.Infrastructure`): EF `DbContext`, configurations/migrations/repository, Identity-backed services and external adapters.
- **Presentation** (`src/ArabClinic.Web`): controllers, ViewModels, Razor views, model binding, authorization/ownership and the composition root.

## Patterns with evidence

### Dependency inversion and DI

Controllers request interfaces, for example `AppointmentsController(IAppointmentService, IAvailabilityService, ...)`; `Infrastructure/DependencyInjection.cs` maps them to scoped implementations. This permits replacement and testing. Without interfaces/composition, controllers would construct EF/provider objects, couple configuration to HTTP actions, and become harder to isolate. Inconsistency: `DashboardController`, `OperationsController`, `SpecializationsController`, and parts of `AdminDoctorsController` inject `ArabClinicDbContext` directly.

### MVC

Controllers accept HTTP input, ViewModels validate presentation concerns, services implement use cases, and Razor views render responses. The conventional route is `{controller=Home}/{action=Index}/{id?}`. `EmailDiagnosticsController` is the one attribute-routed JSON API controller.

### Repository and service layer

Repository Pattern exists only for patients: `IPatientRepository` → `PatientRepository` → `PatientService`. Other services query EF directly. Service Layer exists in `AccountService`, `AppointmentService`, `DoctorScheduleService`, `BillingService`, and peers. Claiming a universal repository/unit-of-work abstraction would be false; EF `DbContext` itself provides change tracking/unit-of-work behavior.

### DTOs and ViewModels

Application records such as `AppointmentDto`, `DoctorDto`, `InvoiceDetailsDto` cross service boundaries without exposing tracked entities. Web ViewModels such as `AppointmentViewModel` carry data annotations and UI-specific fields. Without separation, posted entity graphs could enable over-posting and views would depend on persistence navigations.

### SOLID evaluation

- SRP: layers and provider interfaces are good; `AccountService.UpdateProfileAsync` mixes account, patient, doctor, schedule and change-request logic.
- OCP/DIP: gateway and message-sender interfaces allow provider replacement.
- LSP: both payment gateways implement the same contract; behavior differs deliberately (`Mock` always configured).
- ISP: contracts are generally feature-focused, though `IAccountService` is broad.
- Encapsulation: strong in `Patient`, weak in entities with public setters and string statuses.

## Representative code

```csharp
// src/ArabClinic.Infrastructure/DependencyInjection.cs
services.AddScoped<IAppointmentService, AppointmentService>();
services.AddScoped<IAvailabilityService, AvailabilityService>();
services.AddScoped<IPatientRepository, PatientRepository>();
```

```csharp
// src/ArabClinic.Domain/Patients/Patient.cs
public string FullName { get; private set; } = string.Empty;
public void Archive() { IsArchived = true; ArchivedAt = DateTime.UtcNow; }
```

The first snippet is runtime dependency inversion; the second keeps a domain invariant inside the entity.

