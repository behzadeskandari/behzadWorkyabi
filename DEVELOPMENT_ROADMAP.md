# DEVELOPMENT_ROADMAP

Date: 2026-12-21  
Goal: continue developing the existing BehzadWorkyabi project safely (no rewrite).

## Priority plan

## P0 — Security and critical bugs (do first)

### P0-1: Contain exposed secrets/artifacts (do not rewrite history yet)
- **Description:** Treat `.phase7-live-helper/` browser profile and committed DB connection string as exposed. Stop using exposed credentials; plan revocation/rotation and history purge.
- **Affected files/modules:** `.phase7-live-helper/**` (tracked), `src/Host/IranJob.Api/appsettings.json`, `.gitignore`, docs referencing secrets.
- **Dependencies:** Owner/DBA/admin approval.
- **Acceptance criteria:** Exposed credential rotation plan executed by authorized owner; `.phase7-live-helper/` removed from index; `.gitignore` blocks browser-profile dumps; no secret values in tracked config; history-purge plan approved.

### P0-2: Fix public registration privilege escalation
- **Description:** Change registration to use requested role (or validated DTO role) and enforce only `Candidate`/`Employer` for public registration.
- **Affected files/modules:** `src/Modules/Identity/IranJob.Modules.Identity.Presentation/Controllers/AuthController.cs`, Identity Application validators/service/contracts, related tests.
- **Dependencies:** P0-1 decision not required, but do before running API.
- **Acceptance criteria:** Public register cannot create Admin/SuperAdmin/Recruiter; valid Candidate/Employer registration works; tests cover blocked role escalation.

### P0-3: Sanitize local config/secrets handling
- **Description:** Remove real DB connection string from `appsettings.json`; use user-secrets/env vars; add `.env.example` / config examples with placeholders.
- **Affected files/modules:** `src/Host/IranJob.Api/appsettings*.json`, `DEVELOPMENT.md`, `docs/deployment/PHASE-23-OPERATIONS.md` (if needed), `.gitignore`.
- **Dependencies:** P0-1.
- **Acceptance criteria:** No real credentials in tracked files; local run uses env/user-secrets; docs show placeholders only.

## P1 — Environment and build stability

### P1-1: Install required toolchain (with approval)
- **Description:** Install .NET 8 SDK, Node.js 22 LTS, npm (bundled), optional dotnet-ef; Docker Desktop only with admin approval.
- **Affected files/modules:** machine setup only.
- **Dependencies:** admin rights/policy for Docker.
- **Acceptance criteria:** `dotnet --info`, `node -v`, `npm -v` succeed; Docker/compose available if approved.

### P1-2: Consolidate EmployerProfile project duplication
- **Description:** Make `src/Modules/EmployerProfile/*` the single source of truth (or vice versa) and align solution/project refs/migrations.
- **Affected files/modules:** `IranJob.sln`, `src/Host/IranJob.Api/IranJob.Api.csproj`, root `IranJob.Modules.EmployerProfile.*`, `src/Modules/EmployerProfile/*`.
- **Dependencies:** P1-1 for build verification.
- **Acceptance criteria:** One canonical EmployerProfile location; solution builds; migrations are discoverable and consistent.

### P1-3: Restore/build/test baseline
- **Description:** Run backend restore/build/tests; frontend npm ci/build/tests.
- **Affected files/modules:** solution-wide.
- **Dependencies:** P0-2, P0-3, P1-1.
- **Acceptance criteria:** `dotnet restore/build/test` pass (or issues documented); `npm ci`, `npm run build`, tests pass or known failures logged.

## P2 — Core recruitment workflows

### P2-1: Verify end-to-end identity flow
- **Description:** Test register/login/refresh/logout/me for Candidate/Employer; confirm guards/admin boundaries.
- **Affected files/modules:** Identity module, Angular auth pages/guards/interceptor.
- **Dependencies:** P1-3, safe DB config.
- **Acceptance criteria:** Auth flows pass manually/automated; no privilege escalation; refresh/logout work.

### P2-2: Candidate profile + resume flow
- **Description:** Verify profile CRUD, resume upload/download/delete, completion status.
- **Affected files/modules:** Candidates module + `frontend/iranjob-web/src/app/candidate/*`.
- **Dependencies:** P2-1.
- **Acceptance criteria:** Candidate can complete profile and manage resume with proper validation/authZ.

### P2-3: Employer profile + job posting lifecycle
- **Description:** Verify employer profile, create/edit draft, publish/unpublish/close, public visibility.
- **Affected files/modules:** EmployerProfile, JobPostings, frontend employer/jobs/public jobs.
- **Dependencies:** P2-1.
- **Acceptance criteria:** Employer can manage jobs; public search shows only allowed published jobs.

### P2-4: Application flow
- **Description:** Verify candidate apply, candidate/app employer views, status transitions, ownership rules.
- **Affected files/modules:** JobPostings application controllers/services, frontend candidate/employer application pages.
- **Dependencies:** P2-2, P2-3.
- **Acceptance criteria:** End-to-end apply/review/status updates work with correct authZ.

## P3 — Missing frontend/backend functionality

### P3-1: Messaging and notifications verification
- **Description:** Validate message threads, unread/notification delivery, email opt-in behavior.
- **Affected files/modules:** Messages, Notifications, frontend messages/notifications pages.
- **Dependencies:** P2-1.
- **Acceptance criteria:** Basic messaging/notification flows work; no cross-user data leaks.

### P3-2: Payment sandbox flow hardening
- **Description:** Verify ZarinPal sandbox initiation/callback/verification/idempotency with test config only.
- **Affected files/modules:** Payments module, employer payment UI/return page, config docs.
- **Dependencies:** P2-3, sandbox secrets/config.
- **Acceptance criteria:** Paid publish works in sandbox; cancel/failure/repeat callback are safe/idempotent.

### P3-3: Admin workflows
- **Description:** Verify admin dashboard, user management, job moderation, reference data/settings pages.
- **Affected files/modules:** Identity/JobPostings/ReferenceData/Payments admin endpoints + frontend admin pages.
- **Dependencies:** P2-1.
- **Acceptance criteria:** Admin/SuperAdmin-only actions enforced and functional.

## P4 — AI-powered features (after core is stable)

### P4-1: AI Resume Parser / skills extraction
- **Description:** Extract structured profile/skills from uploaded CV into candidate domain with review UI.
- **Affected files/modules:** Candidates backend + resume storage; new AI service abstraction; frontend resume/profile UX; DB for parsed artifacts.
- **Dependencies:** P2-2, secure secret storage, provider selection.
- **Acceptance criteria:** Uploaded resume produces reviewable structured fields; no auto-overwrite without confirmation.

### P4-2: AI Job Matching / recommendations
- **Description:** Score/rank jobs for candidates based on profile, skills, preferences.
- **Affected files/modules:** Candidates/JobPostings/ReferenceData + new matching service; frontend job recommendations.
- **Dependencies:** P4-1 or solid profile data.
- **Acceptance criteria:** Deterministic scoring + explainable reasons; paginated recommendations.

### P4-3: AI Resume improvement & JD generator
- **Description:** Assistive drafting tools (resume suggestions, employer JD draft).
- **Affected files/modules:** Candidate/JobPostings UI + AI service endpoints.
- **Dependencies:** P2-2/P2-3, AI provider config.
- **Acceptance criteria:** User-triggered drafts/suggestions with editable output and audit/logging.

### P4-4: AI candidate ranking / interview assistant
- **Description:** Rank applicants for a job and generate interview questions/rubrics.
- **Affected files/modules:** JobPostings/Employer applications + AI service; frontend employer application detail.
- **Dependencies:** P2-4, P4-1.
- **Acceptance criteria:** Employer-only, explainable ranking; no automatic hiring decisions.

## P5 — Production deployment, monitoring, monetization

### P5-1: CI/CD and secret scanning
- **Description:** Add GitHub Actions for restore/build/test and secret scanning.
- **Affected files/modules:** `.github/workflows/*`.
- **Dependencies:** P1-3.
- **Acceptance criteria:** PR/CI runs backend+frontend checks; secret scan blocks leaks.

### P5-2: Deployment hardening
- **Description:** Finalize env/secret management, migration runbook, reverse proxy, backups, logging/monitoring.
- **Affected files/modules:** docker/nginx/config/docs/ops scripts.
- **Dependencies:** P0-3, P1-3, P2 flows.
- **Acceptance criteria:** Reproducible deployment with no secrets in source; health checks/alerts/logs documented.

### P5-3: Monetization readiness
- **Description:** Validate paid publish pricing/config, reporting, refunds/failure handling policy.
- **Affected files/modules:** Payments module/admin settings + docs.
- **Dependencies:** P3-2.
- **Acceptance criteria:** Payment lifecycle auditable and configurable per environment.
