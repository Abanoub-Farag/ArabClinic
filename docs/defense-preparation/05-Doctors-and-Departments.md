# Doctors, Departments and Specializations

The model deliberately separates organizational **Department** from clinical **Specialization**. `Department` has many specializations; a specialization optionally belongs to a department; a doctor must reference one specialization. Public `DepartmentsController` confusingly presents specializations as departments, while the actual Department admin lives in `OperationsController`.

## Doctor account and profile

`AdminDoctorsController.Create` → `IAdminDoctorService.CreateAsync`. The service checks an allowed duration and existing specialization, creates an Identity user, assigns Doctor role, creates Doctor, and seeds Sunday–Thursday 09:00–17:00 intervals. If role assignment fails it deletes the user; a failure after role assignment but before doctor save is not wrapped in a shared transaction/compensation.

`AdminDoctorService.SetActiveAsync` changes `IsApproved`; this removes a doctor from public/availability queries but does not lock the Identity account. Admin reset is a separate account operation. Doctor profile requests are reviewed directly in `AdminDoctorsController.ReviewChange`, which applies approved fee/specialization values and writes an AuditLog.

## Search

`DoctorService.SearchAsync` builds an `AsNoTracking` EF query with User, Specialization, schedules and days off; filters approved doctors by text/specialization/location and optionally availability-related date criteria, sorts, counts, paginates and maps to `DoctorSearchResult`.

## Specialization CRUD

`SpecializationService` validates trimmed name (1–100), uniqueness and optional department existence. Delete is rejected while doctors are assigned. Admin `SpecializationsController` uses the service but queries departments directly to populate dropdowns.

## Department management

`OperationsController.Departments/SaveDepartment` is Admin-only, searches/lists departments and creates/updates after required-name and duplicate checks. It directly uses `ArabClinicDbContext`; there is no department application contract/service/repository and no delete action. `IsActive` is used to filter selection options but no exposed action changes it.

## Relationships and persistence

User–Doctor is one-to-one via shared string key with cascade delete. Specialization–Doctor uses restrict delete. Department–Specialization is optional and deletion sets FK null. `DoctorProfileChangeRequest.DoctorId` is not configured as a database FK/navigation, an integrity weakness.

## Key paths

- `src/ArabClinic.Domain/Doctors/Doctor.cs`
- `src/ArabClinic.Domain/Specializations/Specialization.cs`
- `src/ArabClinic.Domain/Common/OperationalEntities.cs`
- `src/ArabClinic.Application/Doctors/DoctorDto.cs`, `IAdminDoctorService.cs`
- `src/ArabClinic.Infrastructure/Services/DoctorService.cs`, `AdminDoctorService.cs`, `SpecializationService.cs`
- `src/ArabClinic.Web/Controllers/DoctorsController.cs`, `AdminDoctorsController.cs`, `DepartmentsController.cs`, `SpecializationsController.cs`, `OperationsController.cs`

