# Controller Reference

Conventional MVC actions use `/{Controller}/{Action}/{id?}` unless an attribute route is stated. Unannotated actions accept GET. POST forms noted below use anti-forgery unless explicitly stated.

## AccountController

Path: `src/ArabClinic.Web/Controllers/AccountController.cs`. Dependencies: `IAccountService`, `IAccountMessageSender`, `ISpecializationService`, `IConfiguration`. Anonymous: `Register()` GET; `Register(RegisterViewModel,CancellationToken)` POST; `AccessDenied()`; `Login(string?)` GET; `Login(LoginViewModel)` POST; `ForgotPassword()` GET/POST; `ResetPassword(email,token)` GET and model POST; `ConfirmEmail(userId,token)` GET. Authorized: `Profile()` GET/model POST; `ChangePassword()` GET/model POST; `SendEmailConfirmation` POST; `Logout` POST. It validates ModelState, maps ViewModels to application requests, generates local callback URLs, sends mail, preserves neutral recovery responses, uses local-only return URLs, and redirects by role/profile outcome.

## AdminDoctorsController

Path: `Web/Controllers/AdminDoctorsController.cs`; entire controller Admin-only. Dependencies: `IAdminDoctorService`, `IAccountService`, `ISpecializationService`, DbContext. `Index(search,active)` filters doctors; `ChangeRequests()` reads pending requests; `ReviewChange(id,approve,notes)` POST applies/declines and audits; `Create()` GET/model POST creates account/profile; `SetActive(id,active)` POST; `ResetPassword(id,newPassword)` POST. Failures use ModelState/TempData/NotFound and redirect.

## AnalyticsController

Path: `Web/Controllers/AnalyticsController.cs`; Admin-only. Dependencies: `IAnalyticsService`, `ArabClinicDbContext`. `Index(from,to,specializationId,doctorId)` renders metrics; `ExportAppointments` and `ExportRevenue` return ClosedXML `.xlsx`; `Print` renders printable view; `Pdf` returns printable HTML/file behavior implemented in the controller. Filters are passed to the analytics service.

## AppointmentsController

Path: `Web/Controllers/AppointmentsController.cs`; controller requires authentication. Dependencies: appointment, availability, doctor, specialization and patient services. `AvailableSlots(doctorId,date)` GET Patient/Admin JSON; `Index(status)` and `Calendar()` apply role-derived IDs; `Details(id)` enforces ownership; `Create(doctorId)` GET and `Create(AppointmentViewModel)` POST Patient/Admin; `Reschedule(id)` GET/model POST Patient/Admin; `Cancel(id)` POST Patient/Doctor/Admin; `Complete(id)` POST Doctor/Admin; `ChangeStatus(id,status)` POST Doctor/Admin. Model validation, Cairo-to-UTC conversion, 24-hour Patient policy, service errors and PRG redirects are explicit.

## ClinicSettingsController

Path: `Web/Controllers/ClinicSettingsController.cs`; Admin-only; dependency `IClinicSettingsService`. `Index()` GET maps DTO to ViewModel; `Index(ClinicSettingsViewModel)` POST validates, updates and redirects.

## CultureController

Path: `Web/Controllers/CultureController.cs`. `Set(culture,returnUrl)` POST with anti-forgery permits supported culture selection, writes the request-culture cookie and redirects only locally.

## DashboardController

Path: `Web/Controllers/DashboardController.cs`; authenticated; injects DbContext directly. `Index(CancellationToken)` detects role and assembles role-specific counts/recent data into `DashboardViewModel` using EF queries.

## DepartmentsController

Path: `Web/Controllers/DepartmentsController.cs`; public. Dependencies: specialization and doctor services. `Index()` lists specializations; `Details(id)` treats specialization ID as the displayed “department” and shows matching doctors. This naming differs from the real Department entity.

## DoctorsController

Path: `Web/Controllers/DoctorsController.cs`. Dependencies: doctor, specialization and schedule services. Public `Index(search,specializationId,location,availableDate,sort,page)` searches/paginates; `Details(id)` loads doctor. Doctor-only `Schedule()` GET and `Schedule(DoctorScheduleViewModel)` POST read the user ID claim, validate and call `IDoctorScheduleService.UpdateAsync`.

## EmailDiagnosticsController

Path: `Web/Controllers/EmailDiagnosticsController.cs`; `[ApiController]`, route `api/admin/email`, Admin-only. Dependencies: account sender, configuration, logger. `POST api/admin/email/test` accepts JSON `TestEmailRequest`, validates configuration without exposing secrets, sends a test and returns JSON success/problem responses.

## HomeController

Path: `Web/Controllers/HomeController.cs`. Dependencies: doctor/specialization services and DbContext. Public `Index` loads featured data; `About`, `Services`, `Terms`, `Privacy`; `Contact()` GET and model POST validate/store `ContactSubmission`; `Error()` disables caching and renders request ID.

## InvoicesController

Path: `Web/Controllers/InvoicesController.cs`; authenticated except webhook. Dependencies: `IBillingService`, `IOnlinePaymentGateway`, configuration. `Index(status)` Admin; `My(status)` Patient; `Details(id)` and `ByAppointment(appointmentId)` enforce ownership; `Pay(RecordPaymentRequest)` POST Admin; `Checkout(id)` POST owner/Admin; `MockCheckout(...)` GET and `CompleteMockCheckout(...)` POST; `Webhook()` anonymous POST, ignores antiforgery and requires gateway signature. Responses include views, redirects, challenge/forbid/not-found/bad-request.

## MedicalRecordsController

Path: `Web/Controllers/MedicalRecordsController.cs`; authenticated. Dependencies: record, visit read/write, patient and appointment services. `Index`; `VisitDetails(id)`; ClinicalStaff `CreateVisit(patientId)` GET/model POST; `Details(id)`; ClinicalStaff `UploadDocument(id,file)` POST (10 MB limit), `DeleteDocument` POST; authorized `DownloadDocument`, `PrintPrescription`, `ByAppointment`; ClinicalStaff `Create(appointmentId)` GET/model POST. Helpers enforce doctor/patient/admin ownership and populate options. File extension/content/ownership rules are handled by controller/service.

## NotificationsController

Path: `Web/Controllers/NotificationsController.cs`; authenticated; dependency `INotificationService`. `Index` scopes by user ID and loads preferences; `MarkRead(id)` POST and `Preferences(emailEnabled,smsEnabled)` POST. The service's mark-read method accepts only ID, so controller must first rely on its current implementation; this deserves an ownership review.

## OperationsController

Path: `Web/Controllers/OperationsController.cs`; Admin-only; injects DbContext. `Contacts(status,search)`; `Audit(search,action,entity,from,to)`; `Departments(search)`; `SaveDepartment(id,name,description)` POST with required/duplicate checks; `ContactStatus(id,status)` POST normalizes status. Uses direct EF queries and TempData.

## PatientsController

Path: `Web/Controllers/PatientsController.cs`; authenticated. Dependencies: patient, appointment, medical-visit and account services. Admin `Index`, `Archived`, `Create` GET/POST, `Delete` confirmation/POST archive and `Restore` POST. Doctor `Assigned`. `Details(id)` checks Patient ownership and Doctor relationship. `MyProfile` redirects. `Edit` is Admin/Patient-decorated but Patient is redirected to Account profile; POST validates and updates.

## SpecializationsController

Path: `Web/Controllers/SpecializationsController.cs`; Admin-only. Dependencies: specialization service and DbContext. `Index(search)`, `Create` GET/POST, `Edit` GET/POST, `Delete` POST. Service handles uniqueness/relationship rules; direct EF supplies active department dropdowns.

