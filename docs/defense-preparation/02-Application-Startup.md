# Application Startup and Request Lifecycle

Source: `src/ArabClinic.Web/Program.cs`.

1. `WebApplication.CreateBuilder(args)` creates configuration, logging, environment and DI containers.
2. Optional Data Protection key persistence uses `DataProtection:KeysPath`, preserving cookie/token decryptability across restarts.
3. `AddApplication().AddInfrastructure(configuration)` registers application and infrastructure dependencies.
4. `AddIdentity<ApplicationUser, IdentityRole>` sets password length 8, digit/uppercase requirements, five-attempt lockout and unique email. Dynamic clinic settings—not Identity's static option—enforce confirmation in `AccountService`.
5. `AddEntityFrameworkStores<ArabClinicDbContext>()` persists users/roles/tokens; default token providers create confirmation/reset tokens.
6. The application cookie redirects unauthenticated users to `/Account/Login`, forbidden users to `/Account/AccessDenied`, and slides expiration. Security stamps are revalidated every minute.
7. MVC and `en-US`/`ar-EG` localization are registered.
8. At startup a scope resolves the DbContext. Relational databases run `MigrateAsync`; InMemory runs `EnsureCreatedAsync`. `DbInitializer.SeedAsync` and `IdentityInitializer.SeedAsync` then seed business/reference data, roles and optional admin. Startup fails fast on error.

## Middleware order

```text
Exception handler/HSTS (production)
HTTPS redirection
Static files
Routing
Request localization
Authentication
Authorization
AuditLoggingMiddleware
Health checks and controller endpoints
```

Static files precede routing/auth so public CSS/images are served cheaply. Authentication must construct `HttpContext.User` before authorization evaluates roles. Audit middleware runs after authorization, so it sees the authenticated identity; rejected requests may be handled before it. There is no `AddSession`/`UseSession`; Identity uses cookies, not ASP.NET server session.

## Concrete booking request trace

```mermaid
sequenceDiagram
  participant B as Browser
  participant M as Middleware
  participant C as AppointmentsController
  participant S as AppointmentService
  participant EF as ArabClinicDbContext
  participant DB as SQL Server
  B->>M: POST /Appointments/Create + antiforgery cookie/token
  M->>M: HTTPS, routing, localization, cookie auth, role authorization
  M->>C: model-bound AppointmentViewModel
  C->>C: ModelState + Cairo local to UTC + patient identity
  C->>S: BookAppointmentAsync(request)
  S->>EF: doctor/schedule/day-off + overlap/patient queries
  EF->>DB: parameterized SELECTs
  S->>EF: Appointment + history + Invoice + Notifications
  EF->>DB: SaveChangesAsync transaction
  S-->>C: success/error and appointment ID
  C-->>B: redirect to Details or validation view
```

EF batches a single `SaveChangesAsync` in a transaction where supported. It does not make the earlier overlap query atomic with a database range lock. The exact-start unique index is the final protection only for identical starts.

Health endpoints: `/health/live` runs no checks, `/health/ready` runs tagged database readiness, and `/health` runs all registered checks.

