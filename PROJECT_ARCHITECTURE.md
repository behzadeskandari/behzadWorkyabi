# PROJECT_ARCHITECTURE

Date: 2026-12-21  
Repository: `C:\behzad\behzadWorkyabi` (origin: https://github.com/behzadeskandari/behzadWorkyabi.git)

## 1) High-level shape (verified)

- **Style:** .NET modular monolith + Angular SPA frontend.
- **Backend:** ASP.NET Core Web API (`net8.0`), EF Core + SQL Server, ASP.NET Core Identity/JWT auth, Swagger (dev), Serilog, health checks.
- **Frontend:** Angular 19 (standalone components, SCSS), served by `ng serve` in dev; Nginx container for full-stack Docker profile.
- **DB:** SQL Server 2022 (Docker compose service). Migrations exist per module; production startup migrations are intentionally disabled by config validator.
- **Tests:** `Tests/IranJob.UnitTests` and `Tests/IranJob.IntegrationTests` (xUnit/FluentAssertions; integration uses `Microsoft.AspNetCore.Mvc.Testing` + SQLite/SQL Server packages).

## 2) Solution / folder structure

```
src/
  BuildingBlocks/
    IranJob.SharedKernel/
    IranJob.BuildingBlocks.Infrastructure/
  Host/IranJob.Api/                  # API host/composition root
  Modules/
    Candidates/                       # Application/Domain/Infrastructure/Presentation
    EmployerProfile/                  # Application/Domain/Infrastructure/Presentation
    Identity/
    JobPostings/
    Messages/
    Notifications/
    Payments/
    ReferenceData/
frontend/iranjob-web/                 # Angular 19 app
Tests/
  IranJob.UnitTests/
  IranJob.IntegrationTests/
docker/                               # API + web Dockerfiles
docs/                                 # architecture + deployment/ops notes
```

**Notable structural issue:** `IranJob.Modules.EmployerProfile.*` project folders also exist at the repository root (duplicate/old location) in addition to `src/Modules/EmployerProfile/*`. The solution (`IranJob.sln`) references the root-level EmployerProfile projects, while `src/Host/IranJob.Api/IranJob.Api.csproj` references `..\..\..\IranJob.Modules.EmployerProfile.*` (root-level) as well. This is confusing and risky for maintenance/build consistency.

## 3) Backend composition (API host)

- Entry point: `src/Host/IranJob.Api/Program.cs`
- Registers modules via DI extensions: Infrastructure, Identity, Candidates, EmployerProfile, ReferenceData, JobPostings, Payments, Notifications, Messages.
- Auth/rate limiting/CORS configured in host + Identity module.
- Controllers are registered by adding application parts for each module's presentation assembly.
- Health endpoints: `/health` (live) and `/health/ready`.
- Static files: serves `wwwroot` and maps `/uploads` to `<ContentRoot>/uploads`.
- Development: Swagger enabled; dev seed hook exists but is commented out.
- Production safeguards: `ProductionConfigurationValidator` enforces non-placeholder DB/JWT config, explicit CORS origins (HTTPS in prod), no startup migrations, explicit payment settings.

## 4) Module inventory (verified by controllers/migrations)

| Module | Responsibility (observed) | Controllers (Presentation) | DB migrations |
|---|---|---:|---|
| Identity | Registration/login/refresh/logout/me, admin dashboard/users, roles/JWT/refresh tokens/lockout/audit | `AuthController`, `AdminController` | Yes (`IdentityDbContext`) |
| Candidates | Candidate profile + resume/completion related endpoints | `CandidateProfileController`, `CandidateResumeController` | Yes |
| EmployerProfile | Employer/company profile (service/infra exists; controller not found in src presentation scan) | None found in `src/Modules/EmployerProfile/.../Presentation` | No migration folder under `src/.../Infrastructure` (root duplicate has migrations) |
| JobPostings | Employer job CRUD/publish lifecycle, public job search/details, candidate applications/preferences, employer/admin job/application flows | 7 controllers incl. `EmployerJobsController`, `PublicJobsController`, `JobApplicationsController`, admin/candidate/employer controllers | Yes |
| Payments | Payment initiation/verification/status, ZarinPal integration, admin/superadmin payment/settings | `PaymentController`, `SuperAdminPaymentsController`, `SuperAdminSettingsController` | Yes |
| Notifications | In-app notifications (+ email notification infrastructure referenced by tests) | `NotificationsController` | Yes |
| Messages | Messaging between parties | `MessagesController` | Yes |
| ReferenceData | Categories, locations, skills, employment types, work arrangements, salary currencies | 6 controllers | Yes |

## 5) Frontend structure (verified)

- App entry/routes: `frontend/iranjob-web/src/app/app.routes.ts` (standalone, lazy-loaded feature pages).
- Areas: `auth`, `candidate`, `employer`, `jobs`, `messages`, `notifications`, `admin`, `reference-data`, `core`, `shared`, `layout`.
- Auth: login/register/account pages, guards (`authGuard`, `roleGuard`), interceptor/service pattern present.
- Employer flows: profile, job list/form, applications list/detail, payment return.
- Candidate flows: profile, resume, applications list/detail, saved jobs, job alerts, dashboard.
- Admin area: lazy-loaded routes with Admin/SuperAdmin role guard.
- API config: `environment.development.ts` -> `http://localhost:5158`; production uses same-origin `apiBaseUrl: ''`.

## 6) Cross-cutting/runtime behavior

- **Auth:** JWT bearer + refresh-token cookie/CSRF pattern (per code/docs); Identity module applies auth middleware.
- **CORS:** policy `Frontend` from configured allowed origins; credentials allowed.
- **Rate limiting:** auth policy configured.
- **Validation/exception handling:** FluentValidation in Identity; global exception handler middleware used.
- **Storage:** uploads served from local `uploads` folder (`/uploads` static path).
- **Payments:** ZarinPal sandbox/live settings via config; publish flow tied to payments.

## 7) Key architectural risks observed

1. **Duplicate EmployerProfile module locations** (root + src) with solution pointing to root copies; potential drift/migration confusion.
2. **Security-critical config committed** (`appsettings.json` contains real-looking connection string; `.phase7-live-helper` browser profile tracked).
3. **Auth registration bug** (`AuthController.Register` passes hardcoded `"SuperAdmin"` role) — conflicts with intended public-role restriction.
4. **No CI workflow files detected** under `.github` in current workspace.
5. **Environment readiness gap** on this machine (no .NET/Node/Docker installed) blocks build/test verification.
