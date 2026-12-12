# Deployment and DevOps

## Current CI/CD

Actual workflow: `.github/workflows/pipeline.yml`. Pull requests to main build/test/package; pushes to main/dev and version tags run the build job; main pushes or manual dispatch can deploy. The job restores locked dependencies, verifies formatting, Release-builds with warnings as errors, restores pinned tools, runs tests+coverage, checks pending EF model changes, publishes `ArabClinic.Web`, removes development config, validates required IIS files, and uploads package/log artifacts.

The Somee job downloads the exact verified artifact, validates required GitHub secrets/variables, creates production configuration from secrets, uses FTP/explicit-or-implicit FTPS, manages IIS `app_offline.htm`, uploads, removes offline marker and retries live health/static checks. Configuration proves intent, not that a historical deployment succeeded.

## Startup/database lifecycle

Unlike stale `docs/DEPLOYMENT.md`, current `Program.cs` automatically calls `Database.MigrateAsync()` on relational startup. Therefore an app deployment can change schema; database permissions, backup and backward compatibility are production concerns. It then seeds domain data and roles/admin.

## Containers

`Dockerfile` restores locked packages and publishes in SDK 9 image, then runs as non-root `$APP_UID` in ASP.NET 9 image on port 8080. Data Protection keys and medical documents are volumes; liveness uses curl. `compose.yaml` starts SQL Server 2022 with persistent volume/health check and the web container after DB health.

## Environment configuration

Production requires `ConnectionStrings__ArabClinic`, provider credentials/endpoints, sender identity, data-protection/document paths and optional admin seed. GitHub secrets carry FTP, DB and email credentials. Do not commit `.env`, production settings or keys. Development selects Mock payments in `appsettings.Development.json`.

## Git-to-host sequence

```mermaid
flowchart LR
  Push --> Checkout --> Restore --> Format --> Build --> Test --> MigrationCheck --> Publish --> Validate --> Artifact
  Artifact --> ConfigFromSecrets --> OfflineMarker --> FTPUpload --> RemoveMarker --> HealthVerify
```

## Documentation inconsistency

`docs/DEPLOYMENT.md` references nonexistent `.github/workflows/deploy.yml`, `ArabClinic.Api.dll`, and `src/ArabClinic.Api`; treat it as obsolete. The workflow itself and `ArabClinic.Web.csproj` are authoritative.

