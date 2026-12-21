# BUILD_AND_TEST_REPORT

Date: 2026-12-21
Scope: Build/test verification only (Task 2). No DB migrations, no production DB connection, no dependency upgrades, no package-lock regeneration, no `npm audit fix --force`, no git history/file-tracking changes.

## Environment (verified)

| Item | Value |
|---|---|
| .NET SDK | 8.0.428 (`C:\Program Files\dotnet\sdk`) |
| .NET runtime | Microsoft.NETCore.App 8.0.34 (also AspNetCore/WindowsDesktop 8.0.34) |
| Node.js | v22.24.0 |
| npm | 10.9.9 (`npm.cmd`; `npm.ps1` blocked by PowerShell execution policy) |
| Docker | Not installed / not on PATH |
| Chrome (for frontend tests) | `C:\Program Files\Google\Chrome\Application\chrome.exe` present |
| Edge | `C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe` present |

## Important pre-existing context (disclosed)

- Before this Task 2 run, `nuget.config` was changed in this workspace to remove a missing local VS offline package source (`C:\Program Files (x86)\Microsoft SDKs\NuGetPackages\`) that caused `dotnet restore` to fail with NU1301. Only `nuget.org` remains. This was a local-build unblocker; no package versions changed.
- Earlier P0 changes already present in workspace (not part of Task 2): `AuthController.Register` role-escalation fix and `.gitignore` browser-profile entries. No tracked files removed, no history rewrite.
- `src/Host/IranJob.Api/appsettings.json` still contains a real-looking external DB connection string (not printed). No DB commands/migrations were run.

## Commands / results

### 1) npm ci (frontend) - exit reason investigation
- **Exact command:** `Set-Location C:\behzad\behzadWorkyabi\frontend\iranjob-web; & "C:\Program Files\nodejs\npm.cmd" ci --registry=https://registry.npmjs.org --no-audit`
- **Exit code:** 0
- **Passed/failed:** Passed (packages installed)
- **Evidence:** `added 953 packages in 24s`; `node_modules=present` (551 entries).
- **Note on earlier `npm ci` (without `--no-audit`):** exited code 1 after install completed and reported `62 vulnerabilities (2 low, 35 moderate, 20 high, 5 critical)`. Packages were already present. The non-zero exit was due npm audit/vulnerability report in that run; confirmed by successful `npm ci --no-audit` (exit 0).
- **Blocks development:** No (dependencies installed).

### 2) dotnet restore
- **Exact command:** `$env:Path = [Machine+User PATH]; Set-Location C:\behzad\behzadWorkyabi; dotnet restore IranJob.sln`
- **Exit code:** 0
- **Passed/failed:** Passed
- **Relevant output:** all projects restored (including `IranJob.Api`, unit/integration tests, module projects).
- **Prior failure (same command before nuget.config fix):** exit code 1, NU1301 `The local source 'C:\Program Files (x86)\Microsoft SDKs\NuGetPackages\' doesn't exist.` Root cause: `nuget.config` referenced a missing local offline source. Fix: removed missing source entry, kept `nuget.org`.
- **Blocks development:** No (resolved).

### 3) dotnet build
- **Exact command:** `$env:Path = [Machine+User PATH]; Set-Location C:\behzad\behzadWorkyabi; dotnet build IranJob.sln --no-restore`
- **Exit code:** 0
- **Passed/failed:** Passed (0 errors, 11 warnings)
- **Warnings (11):**
  - `src/Modules/Candidates/IranJob.Modules.Candidates.Domain/Entities/CandidateResume.cs(29,27)` CS0108: `CandidateResume.CreatedAt` hides inherited `Entity.CreatedAt`.
  - `src/Modules/Candidates/IranJob.Modules.Candidates.Domain/Entities/CandidateResume.cs(30,27)` CS0108: `CandidateResume.UpdatedAt` hides inherited `Entity.UpdatedAt`.
  - `IranJob.Modules.EmployerProfile.Domain/Entities/EmployerProfile.cs(29,31)` CS0108: `EmployerProfile.CreatedAt` hides inherited `Entity.CreatedAt`.
  - `IranJob.Modules.EmployerProfile.Domain/Entities/EmployerProfile.cs(30,32)` CS0108: `EmployerProfile.UpdatedAt` hides inherited `Entity.UpdatedAt`.
  - `src/Modules/Payments/IranJob.Modules.Payments.Infrastructure/Services/SettingsService.cs(14,78)` CS9113: parameter `lockService` unread.
  - `src/Modules/Payments/IranJob.Modules.Payments.Infrastructure/Services/SettingsService.cs(16,36)` CS0414: field `ConcurrentUpdateMessage` assigned but never used.
  - `src/Modules/Notifications/IranJob.Modules.Notifications.Infrastructure/Services/NotificationService.cs(148,31)` CS1998: async method lacks `await`.
  - `src/Modules/Candidates/IranJob.Modules.Candidates.Presentation/Controllers/CandidateProfileController.cs(112,39)` CS8602: possible null dereference.
  - `src/Modules/Payments/IranJob.Modules.Payments.Presentation/Controllers/SuperAdminSettingsController.cs(22,22)` CS9113: parameter `dbContext` unread.
  - `src/Modules/JobPostings/IranJob.Modules.JobPostings.Infrastructure/Services/JobApplicationService.cs(278,52)` CS8602: possible null dereference.
  - `src/Host/IranJob.Api/DevSeedData.cs(297,42)` CS8625: null literal to non-nullable reference.
- **Root cause (warnings):** mixed code-quality issues (member hiding in domain entities, unused params/fields, async-without-await, nullable warnings). No build errors.
- **Blocks development:** No for build; warnings should be triaged.

### 4) Backend unit tests
- **Exact command:** `$env:Path = [Machine+User PATH]; Set-Location C:\behzad\behzadWorkyabi; dotnet test Tests/IranJob.UnitTests/IranJob.UnitTests.csproj --no-build`
- **Exit code:** 0
- **Passed/failed:** Passed
- **Result:** `Failed: 0, Passed: 47, Skipped: 0, Total: 47`
- **Blocks development:** No.

### 5) Backend integration tests
- **Exact command:** `$env:Path = [Machine+User PATH]; Set-Location C:\behzad\behzadWorkyabi; dotnet test Tests/IranJob.IntegrationTests/IranJob.IntegrationTests.csproj --no-build`
- **Exit code:** 0
- **Passed/failed:** Passed
- **Result:** `Failed: 0, Passed: 175, Skipped: 0, Total: 175`
- **Safety note:** Integration tests use `CustomWebApplicationFactory` with in-memory SQLite (`Mode=Memory;Cache=Shared`) and Testing environment; no production DB connection, no migrations run.
- **Blocks development:** No.

### 6) Frontend build
- **Exact command:** `$env:Path = [Machine+User PATH]; Set-Location C:\behzad\behzadWorkyabi\frontend\iranjob-web; & "C:\Program Files\nodejs\npm.cmd" run build`
- **Exit code:** 0 (confirmed by rerun with `$LASTEXITCODE` capture and presence of `dist/iranjob-web/browser/index.html`)
- **Passed/failed:** Passed (build artifacts generated)
- **Relevant warnings:** Angular budget warnings only:
  - `src/app/jobs/pages/job-search.component.scss` exceeded maximum budget (4.00 kB budget, 6.03 kB actual).
  - `src/app/admin/pages/payments/payments.component.scss` exceeded maximum budget (4.00 kB budget, 4.57 kB actual).
- **Note:** An earlier captured invocation showed exit code 1 in PowerShell transcript while still printing `Application bundle generation complete`; clean rerun confirmed `EXIT:0` and generated dist.
- **Blocks development:** No (warning-level budget overruns; build succeeds).

### 7) Frontend tests
- **Exact command:** `$env:Path = [Machine+User PATH]; Set-Location C:\behzad\behzadWorkyabi\frontend\iranjob-web; & "C:\Program Files\nodejs\npm.cmd" run test -- --watch=false --browsers=ChromeHeadless`
- **Exit code:** 1
- **Passed/failed:** Failed (1 failing test)
- **Result:** `TOTAL: 1 FAILED, 167 SUCCESS` (168 total)
- **Failing test:** `Reference data services and selectors shows skill API errors and leaves loading state` (`src/app/reference-data/services/reference-data.spec.ts`)
- **Error details:**
  - `Expected 'بارگذاری مهارت‌ها انجام نشد. تلاش دوباره ' to contain 'Unable to load skills.'`
  - `TypeError: Cannot read properties of null (reading 'disabled')` at `reference-data.spec.ts` (selector expects a `select` element).
- **Root cause (observed):** Test is out of sync with current component behavior/UI. `SkillSelectComponent` renders Persian error text (`بارگذاری مهارت‌ها انجام نشد.`) and a checkbox-list UI (no `<select>` element) (`src/app/reference-data/components/skill-select.component.ts/html`), but the spec asserts English text and `select.disabled`.
- **Blocks development:** Partially. Frontend build passes; backend tests pass. This failing spec blocks a clean frontend test baseline and should be corrected (test or component contract) before relying on CI test gates.

## npm audit (investigation only; no fixes applied)

- **Command:** `npm audit --omit=dev --json` (also observed npm audit summary during `npm ci`)
- **Observed:** 62 vulnerabilities reported during install summary (2 low, 35 moderate, 20 high, 5 critical). `npm audit --omit=dev --json` reports high/moderate issues in Angular packages (examples: `@angular/common` high advisories including XSRF token leakage via protocol-relative URLs and other reported issues; `@angular/compiler` high XSS/sanitization advisories; affected ranges include Angular 19.x). Fix suggestions include major upgrades (e.g. Angular 22.x) which are breaking.
- **Action taken:** Investigation only. **Did not run** `npm audit fix` or `npm audit fix --force`. No dependency upgrades / no package-lock regeneration.
- **Risk/blocker:** Security risk in dependencies exists (not build-blocking). Remediation requires planned dependency upgrade path (Angular major/version alignment) and regression testing.

## Not run / blocked (by design or environment)

- `npx ng version` / global Angular CLI check: not fully verified via npx (npm registry exec lookup failed in this environment earlier); Angular build/test used local project tooling via npm scripts.
- Docker/compose verification: Docker not installed.
- DB migrations / runtime app startup against DB: not run (prohibited / no safe local DB configured).
- Integration tests requiring production DB: none run; existing integration suite uses in-memory SQLite.

## Overall status

| Area | Status | Notes |
|---|---|---|
| Backend restore | PASS | After removing missing local NuGet source from `nuget.config` |
| Backend build | PASS | 0 errors, 11 warnings |
| Backend unit tests | PASS | 47/47 |
| Backend integration tests | PASS | 175/175, in-memory SQLite |
| Frontend dependency install | PASS | `npm ci --no-audit` exit 0 |
| Frontend build | PASS | dist generated; 2 SCSS budget warnings |
| Frontend tests | FAIL | 1/168 failed (reference-data spec mismatch) |
| npm audit | UNRESOLVED (investigated) | vulnerabilities present; no auto-fix applied |

**No item marked COMPLETE beyond what passed verification above.**
