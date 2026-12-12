# Patient Management

`Patient : Entity` is the most behavior-rich domain entity. Its GUID is generated in the base entity unless supplied to align with an Identity user ID. Constructors and update methods normalize/validate name/date; setters are private. `Archive()` sets `IsArchived`/`ArchivedAt`; `Restore()` clears them.

## Layered path

`PatientsController` → `IPatientService` → `PatientService` → `IPatientRepository` → `PatientRepository` → `ArabClinicDbContext`. This is the repository pattern's complete implementation in the project. `PatientService` maps entities to immutable `PatientDto` and never exposes tracked entities to MVC.

## Operations

- Admin list/search: service returns active patients; controller applies case-insensitive in-memory name search.
- Doctor assigned list: repository selects distinct, nonarchived patients with noncancelled/nonrejected appointments for that doctor.
- Details: patient ownership is checked; doctors need a linked appointment; view combines appointments and visit history.
- Create/update: ViewModel annotations and `IValidatableObject` run first; domain rules run again. Exceptions become ModelState errors.
- Delete: actually `Archive`; then account is indefinitely locked and security stamp updated.
- Restore: clears archive and reenables account.
- Self profile: patients edit via `AccountController/Profile`, not the Patients Edit POST (which redirects them).

## Configuration

`PatientConfiguration` maps max lengths and `date`, makes IDs non-generated, and restricts patient deletion when appointments exist. User–Patient is optional with `SetNull`, allowing an admin-created patient without an account. Billing is reached indirectly: Patient → Appointment → Invoice.

## Tests

Domain tests cover creation/update/archive restoration invariants; application tests cover service behavior; repository tests exercise EF InMemory queries. Missing cases include controller authorization and account-lock compensation failures.

