# ArabClinic

ArabClinic is a server-rendered ASP.NET Core MVC application organized with clear dependency boundaries.

## Structure

```text
src/
  ArabClinic.Web/             MVC controllers, Razor views, and application composition
  ArabClinic.Application/     Use cases and application contracts
  ArabClinic.Domain/          Entities and domain rules
  ArabClinic.Infrastructure/  Persistence and external integrations
tests/
  ArabClinic.UnitTests/       Fast domain and application tests
```

Dependencies point inward: `Web -> Application/Infrastructure`,
`Infrastructure -> Application/Domain`, and `Application -> Domain`.

## Feature status

### Implemented

- Patient registration
- Login and logout
- Patient, Doctor, and Admin roles
- Role-based authorization
- Role-specific navigation and dashboards
- Patient profile creation
- Patient profile editing
- Patient archive functionality
- Restore archived patients
- Doctor listing and details
- Doctor creation by Admin
- Doctor activation and deactivation
- Doctor details editing
- Doctor password reset by Admin with session invalidation
- Doctor working schedule management
- Doctor days-off management
- Full appointment calendar with role-aware event details
- Appointment booking
- Available appointment slots
- Prevention of duplicate bookings
- Appointment cancellation
- Appointment rescheduling
- Appointment status management
- Appointment creation by Admin/receptionist
- Medical visits
- Medical records
- Basic prescriptions
- Printable prescriptions and patient prescription history
- Medical document upload and download
- Invoices
- Manual payment recording by Admin
- Idempotent online-payment checkout and signed webhook processing
- In-app notifications
- Email/SMS notification preferences and retrying background delivery
- Terms and Privacy pages
- Password validation checklist
- Change password
- Forgot and reset password
- Email confirmation workflow
- Account name and email editing
- Patient account access control through archive and restore
- Specialization management
- Clinic settings management
- Arabic/English language toggle
- Application-wide Arabic translation and RTL layout support
- Dashboard statistics, analytics filters, printable views, PDF, and XLSX reports
- Dedicated patient invoice list
- Department management
- Stored contact submissions and Admin inbox
- Audit-log schema and Admin viewer
- Doctor profile change-request approval workflow
- Search, sorting, filtering, and pagination
- Persistent Data Protection key storage
- Live and database-readiness health checks
- Database migrations and seeding
- Initial Admin account seeding
- Docker and SQL Server configuration
- CI/CD deployment workflows
- Health-check endpoint

### Requires environment activation

All application-owned features are implemented. The following adapters remain
inactive until the deployment owner supplies real service accounts and host
configuration:

- SMTP credentials for live email delivery.
- SMS provider endpoint and bearer token.
- Payment-provider endpoint, API key, and webhook signing secret.
- Production SQL Server, Data Protection storage, medical-document storage,
  public URL, FTP credentials, and monitoring/alerting destination.

The CI workflow builds, audits, runs the automated test suite, publishes,
deploys, and verifies readiness. A live rollback drill still requires access to
the production host and its retained previous deployment package.

## Local development

Install the .NET SDK version selected by `global.json`. ArabClinic requires a
SQL Server connection string named `ConnectionStrings:ArabClinic` during
startup. The repository intentionally does not contain one because connection
strings may include credentials. If it is missing, startup stops with:

```text
Connection string 'ArabClinic' is not configured.
```

### Windows and Visual Studio

For SQL Server LocalDB, run these commands from the repository root in
PowerShell or a terminal:

```powershell
dotnet user-secrets set "ConnectionStrings:ArabClinic" "Server=(localdb)\MSSQLLocalDB;Database=MediCare;Trusted_Connection=True;TrustServerCertificate=True;" --project src/ArabClinic.Web
dotnet tool restore
dotnet ef database update --project src/ArabClinic.Infrastructure --startup-project src/ArabClinic.Web
```

For SQL Server Express, use this connection string instead:

```powershell
dotnet user-secrets set "ConnectionStrings:ArabClinic" "Server=.\SQLEXPRESS;Database=MediCare;Trusted_Connection=True;TrustServerCertificate=True;" --project src/ArabClinic.Web
```

Restart Visual Studio after setting user secrets, then select
`ArabClinic.Web` as the startup project.

### macOS, Linux, or Docker Desktop

On macOS/Linux, SQL Server LocalDB is not available. Create the local Docker
configuration, replace the example password, then start SQL Server. It is
exposed on `localhost:1433`.

```bash
cp .env.example .env
docker compose up -d db
```

On Windows PowerShell, copy the example with:

```powershell
Copy-Item .env.example .env
```

Edit `.env` and replace the placeholder with a strong local password:

```dotenv
MSSQL_SA_PASSWORD=replace-with-a-strong-local-password
```

`.env.example` is a committed template used by Docker Compose. The real `.env`
file is ignored by Git. Visual Studio and `dotnet run` do not automatically
load `.env`; use .NET User Secrets for those workflows.

To run the web application directly while SQL Server runs in Docker, configure
the matching connection string:

```bash
dotnet user-secrets set "ConnectionStrings:ArabClinic" \
  "Server=localhost,1433;Database=MediCare;User Id=sa;Password=<the password from .env>;Encrypt=False;TrustServerCertificate=True" \
  --project src/ArabClinic.Web
dotnet tool restore
dotnet ef database update \
  --project src/ArabClinic.Infrastructure \
  --startup-project src/ArabClinic.Web
```

### Build and run

```bash
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release
dotnet run --project src/ArabClinic.Web
```

The web application is available at the root URL. Liveness is exposed at
`/health/live`; database readiness is exposed at `/health/ready`; `/health`
checks all registered dependencies.

Authentication uses Patient, Doctor, and Admin roles. Configure the first admin
with user secrets for local development:

```bash
dotnet user-secrets set "AdminSeed:Email" "admin@arabclinic.com" --project src/ArabClinic.Web
dotnet user-secrets set "AdminSeed:Password" "<a strong unique password>" --project src/ArabClinic.Web
dotnet user-secrets set "AdminSeed:FullName" "Clinic Administrator" --project src/ArabClinic.Web
```

To run in a container:

```bash
docker compose up --build
```

The web application is then available at `http://localhost:8080`.

### External delivery, payments, and document configuration

Password recovery, email confirmation, and background email notifications use
Brevo's transactional email API. Create a Brevo API key and verify the sender
address or its domain in Brevo before configuring the application. Keep the API
key in user secrets locally and in the hosting provider's secret store in
production.

```text
Email__From
Email__FromName
Email__Brevo__ApiKey
Notifications__Sms__Endpoint
Notifications__Sms__Token
Payments__Endpoint
Payments__ApiKey
Payments__WebhookSecret
Payments__Currency
```

### Optional Gemini symptom routing

The patient **Examine Yourself** page always has a local rule-based specialty
fallback. To enable Gemini-assisted routing, keep the API key outside source
control and configure:

Use ASP.NET Core environment-variable names (`__` represents a configuration
section separator):

```bash
export Gemini__Enabled=true
export Gemini__ApiKey="<your Google AI Studio API key>"
export Gemini__Model="gemini-2.5-flash"
dotnet run --project src/ArabClinic.Web
```

For Docker Compose, copy `.env.example` to `.env`, replace the Gemini values,
and run `docker compose up --build`. Compose forwards those variables to the
web container. A plain `dotnet run` does not load `.env` automatically; either
export the variables as above or load the file into the shell first:

```bash
set -a
source .env
set +a
dotnet run --project src/ArabClinic.Web
```

Gemini suggestions are clinic-routing guidance only, not diagnoses. Emergency
warning signs bypass AI and direct the patient to urgent care.

Local configuration example:

```bash
dotnet user-secrets set "Email:From" "verified-sender@example.com" --project src/ArabClinic.Web
dotnet user-secrets set "Email:FromName" "ArabClinic" --project src/ArabClinic.Web
dotnet user-secrets set "Email:Brevo:ApiKey" "<your Brevo API key>" --project src/ArabClinic.Web
```

The sender email must exactly match a sender verified in Brevo, or belong to a
domain authenticated in the Brevo account. Never place the API key in
`appsettings.json`, `.env.example`, source control, or client-side code.

The generic SMS and payment adapters send JSON over HTTPS with bearer
authentication. Configure provider-side field mapping or replace the adapter
when a vendor requires a proprietary protocol. Payment callbacks must send the
configured HMAC-SHA256 signature in `X-Signature`; repeated callbacks are
idempotent by transaction reference.

Medical documents are stored outside the public web root. Set
`MedicalDocuments__Path` to a persistent, access-controlled directory in
production. Uploaded files are limited to PDF, PNG, and JPEG files of at most
10 MB and are served only through authorized controller actions.

## Production deployment requirements

The hosting environment must provide:

- .NET 9 ASP.NET Core Hosting Bundle (IIS) or a .NET 9 container runtime.
- SQL Server reachable by the web application.
- `ConnectionStrings__ArabClinic` with the production SQL Server connection.
- `AdminSeed__Email`, `AdminSeed__Password`, and optionally
  `AdminSeed__FullName` for initial admin access. Remove the admin password from
  the host configuration after the account has been created.
- Persistent ASP.NET Core Data Protection keys when running more than one
  instance, so authentication cookies survive restarts and load balancing.
- `Email__From`, `Email__FromName`, `Email__Brevo__ApiKey`,
  `Notifications__Sms__*`, and `Payments__*` secrets when the
  corresponding external channels are enabled.

The application applies EF Core migrations and seeds reference data during
startup, so the database login needs schema-change permissions during a
deployment. Restrict those permissions afterward if migrations are managed by
a separate release process. Never commit production connection strings or
admin credentials to this repository.

The Somee workflow additionally requires GitHub repository secrets
`FTP_SERVER`, `FTP_USERNAME`, `FTP_PASSWORD`, `FTP_SERVER_DIR`, and
`DB_CONNECTION_STRING`. The deployment job generates
`appsettings.Production.json` from `DB_CONNECTION_STRING` only after downloading
the verified package, so the secret is not committed or stored in the retained
build artifact. Optional repository variables are `FTP_PROTOCOL`, `FTP_PORT`,
`SITE_BASE_URL`, `DEPLOY_VERIFY_RETRIES`, and `DEPLOY_VERIFY_DELAY_SECONDS`.

## UI template

The MVC presentation adapts the Clinic Bootstrap template by BootstrapMade to
the ArabClinic project modules and Razor routing. The original template source
and license notice are retained in `Clinic-v1.0.0/Readme.txt`.

## CI/CD

- The single `Build, Test, and Deploy` workflow runs quality checks on pull
  requests and pushes. It restores locked dependencies and repository tools,
  checks formatting, builds, tests, verifies EF migrations, validates the IIS
  package, and uploads diagnostic logs.
- Successful pushes to `main` deploy the verified package to Somee and publish
  the multi-architecture container image to `ghcr.io/<owner>/<repository>`.
- Semantic version tags such as `v1.2.3` publish the container image without a
  Somee production deployment.
- **Dependabot** checks NuGet packages, GitHub Actions, and base images weekly.

After the first image is published, set its package visibility and deployment
permissions in GitHub Packages. Complete logs and test reports are available in
the workflow's `pipeline-diagnostics-*` artifact.
