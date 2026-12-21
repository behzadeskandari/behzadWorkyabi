# SECURITY_REMEDIATION_PLAN

Date: 2026-12-21
Scope: Audit-only assessment (Task 4). No fixes applied. No secrets reproduced. No credential rotation, no DB connections/migrations, no git tracking/history changes, no dependency changes.

## Evidence baseline (read-only)

- Inspected config/docs: `src/Host/IranJob.Api/appsettings.json`, `appsettings.Development.json`, `appsettings.Testing.json`, `docker-compose.yml`, `DEVELOPMENT.md`, `docs/deployment/PHASE-23-OPERATIONS.md`, `src/Host/IranJob.Api/Program.cs`, `src/Host/IranJob.Api/Configuration/FrontendCors.cs`, `src/Host/IranJob.Api/Configuration/ProductionConfigurationValidator.cs`.
- Inspected auth code: `src/Modules/Identity/.../AuthController.cs`, `AuthValidators.cs`, `AuthService.cs`, `IdentityRoles.cs`, `ServiceCollectionExtensions.cs`.
- Inspected upload code: `CandidateResumeController.cs`, `ICandidateResumeService.cs`, `CandidateResumeService.cs`.
- Git evidence: `git ls-files -- ".phase7-live-helper"` (count/categories), `git log --all -- .phase7-live-helper` (history presence).
- npm audit (read-only): `npm audit --json`, `npm audit --omit=dev --json` in `frontend/iranjob-web`.

## Findings (prioritized)

### P0-SEC-01 — Committed SQL Server connection string with credentials in base appsettings
- **Severity:** Critical
- **Evidence:** `src/Host/IranJob.Api/appsettings.json:34-36` contains `ConnectionStrings.DefaultConnection` with an external server address (`Data Source=...`), database name, `User Id`, and `Password` (values redacted). Line 35 also contains a commented localhost SQL connection string with a sample password. `appsettings.Development.json` does not override/remove the base connection string (only sets `Database.ApplyMigrationsOnStartup` and CORS). Tracked by git (`git ls-files` shows `src/Host/IranJob.Api/appsettings.json`).
- **Exploitability / impact:** High. Anyone with repo access (or leaked repo copy/history/backup) can obtain DB credentials. If the endpoint is reachable, this can lead to unauthorized DB access, data exfiltration/modification/destruction. Classified as **likely real/non-local credential exposure** because it points to an external IP and is not a localhost/devcontainer-only value; exact environment (prod/staging/shared dev) cannot be proven from code alone.
- **Recommended remediation:** Remove real credentials from tracked config; replace with placeholder/empty value. Load local dev connection via .NET User Secrets or environment variable (`ConnectionStrings__DefaultConnection`). Keep Docker/env-var pattern (`IRANJOB_DB_CONNECTION_STRING`) as documented. Add `appsettings.*.local.json`/secret-handling docs as needed. Rotate/revoke exposed DB credential out-of-band (owner/DBA).
- **Requires explicit approval:** Yes for credential rotation/revocation and for any production config changes. Code/config edit to remove secret from tracked file can be done as a normal change but should be coordinated with secret rotation.

### P0-SEC-02 — Browser profile artifacts tracked in Git (`.phase7-live-helper`)
- **Severity:** Critical
- **Evidence:** `.phase7-live-helper/` exists and is tracked: **172 tracked files** (`git ls-files -- ".phase7-live-helper"`). Categories: Cache 59, Other profile artifact 56, Logs/Locks/Journals 35, Browsing/History DBs 14, Login Data 4, Cookies 2, Local State 1, Preferences 1. History presence: 172 path entries returned by `git log --all --name-only -- .phase7-live-helper`; commits include `84e20c8 2026-10-07 cmt`. `.gitignore` now contains ignore patterns for `.phase7-live-helper/` and browser-profile files (lines 17-22), but tracked files remain tracked.
- **Exploitability / impact:** High. Browser profile artifacts may contain session cookies, saved login metadata, local state, browsing history, and other sensitive data. Exposure scope includes current repo and all clones/forks/copies containing history. Even if untracked later, history retains files.
- **Recommended remediation:** Treat exposed sessions/accounts as compromised; revoke sessions/reset passwords/MFA review out-of-band (owner). Remove from index only after approval (`git rm --cached -r .phase7-live-helper/`) while keeping local files; commit ignore+deindex. Perform approved history purge (git-filter-repo/BFG) to remove sensitive paths from all refs, then coordinated force-push and collaborator re-clone. Add secret/artifact scanning (pre-commit/CI).
- **Requires explicit approval:** Yes. Deindex, history rewrite, force push, and credential/session revocation all require explicit approval/coordination.

### P0-SEC-03 — Public registration privilege escalation (code currently fixed in workspace; verify/merge)
- **Severity:** Critical (original issue); **Mitigated in working tree, unverified in committed baseline**
- **Evidence:** Current workspace code shows `AuthController.Register` passes `request.Role` (`src/Modules/Identity/IranJob.Modules.Identity.Presentation/Controllers/AuthController.cs:32-40`) and has `[AllowAnonymous]` + rate limiting (27-29). Role allowlist enforced by validator (`AuthValidators.cs:23-26` allows only `IdentityRoles.PublicRegistrationRoles`) and service (`AuthService.cs:34-40` rejects roles not in `PublicRegistrationRoles`; `IdentityRoles.cs` defines Candidate/Employer only). Original reported vulnerable pattern (`"SuperAdmin"` hardcoded) is no longer present in current file.
- **Exploitability / impact:** If unfixed version is deployed, anonymous user could self-register privileged role (full admin takeover). In current workspace state, exploit appears blocked by code; still requires test/merge/release verification.
- **Recommended remediation:** Keep allowlist enforcement in validator and service (defense in depth). Add/retain integration test proving Candidate/Employer succeed and Admin/SuperAdmin/Recruiter/invalid roles are rejected. Ensure deployed version includes fix.
- **Requires explicit approval:** No for review; normal approval for code merge/release.

### P1-SEC-04 — Real credential pattern in tracked config + sample passwords in docs
- **Severity:** High
- **Evidence:** `appsettings.json:36` contains real-looking external DB credentials (redacted). `DEVELOPMENT.md:34,42` includes sample/default password (`Your_strong_Password123`) and connection string example; this is documentation but encourages weak/local secret reuse and normalizes secrets in files. `docker-compose.yml` correctly uses env vars/placeholders (good).
- **Exploitability / impact:** Medium-high. Real credential exposure drives P0-SEC-01. Sample passwords can propagate weak credentials into dev environments.
- **Recommended remediation:** Replace docs/examples with placeholders (`<password>`, `<user-secrets>`). Reference env vars/user-secrets. Ensure no real secrets remain in docs/history.
- **Requires explicit approval:** No for doc edits; yes if history cleanup needed.

### P1-SEC-05 — Angular/frontend dependency vulnerabilities (production dependencies affected)
- **Severity:** High
- **Evidence (read-only npm audit):** `npm audit --omit=dev --json` reports **8 vulnerabilities (4 moderate, 4 high)**, all in production Angular packages: `@angular/common` (high: DoS/OOM formatDate; weak cache key hash/cross-request data leakage/state poisoning; cache-key ambiguity/state poisoning; moderate: HttpTransferCache bypass info leak; XSRF token leakage via URL parsing discrepancy), `@angular/compiler` (high: i18n XSS via event-handler attributes; moderate: two-way property binding sanitization bypass XSS; sanitization bypass via directive host bindings), `@angular/core` (high: hydration DOM clobbering/response-cache poisoning; i18n XSS; moderate: sanitization bypass via host bindings), plus transitive `@angular/animations/forms/platform-browser/platform-browser-dynamic/router` ranges <=19.2.25. Full `npm audit --json` reports **62 vulnerabilities (2 low, 35 moderate, 20 high, 5 critical)** including dev/build/test toolchain (e.g., `@angular-devkit/build-angular`, `@angular/build`, `@angular/cli`, esbuild/vite/webpack-dev-server/karma-related transitive advisories) — mostly dev-time/build/test surface.
- **Exploitability / impact:** Production Angular issues may be exploitable depending on app usage (SSR/hydration/HttpTransferCache/i18n/host bindings/URL parsing paths). This app appears client-side SPA with same-origin API in prod config; SSR/hydration-specific issues may be lower risk if SSR not used, but must be validated. Dev-tooling vulns mainly affect developer machine/CI supply chain, not deployed runtime.
- **Recommended remediation:** Plan controlled Angular upgrade within supported patch/minor first where available; if fixes require major (audit indicates major moves to 22.x), schedule full regression test. Prioritize `@angular/common` and compiler/core XSS/cache issues. For dev-only vulns, remediate via toolchain upgrade in same planned Angular/CLI upgrade window. Do not use `npm audit fix --force`.
- **Requires explicit approval:** Yes for dependency upgrades (breaking/major possible) and lockfile changes.

### P2-SEC-06 — CV upload path/size controls need hardening review
- **Severity:** Medium
- **Evidence:** `CandidateResumeController.cs:61-83` accepts upload with `[DisableRequestSizeLimit]` and checks only null/zero length. `CandidateResumeService.cs:85-140` validates via `cvUploadValidator` (not shown here), stores file under `Directory.GetCurrentDirectory()/options.CvStoragePath` with generated GUID name and original extension, writes stream to disk. Download reads file by stored name and returns content type. `Program.cs:185-193` serves `/uploads` as static files from content root `uploads` folder.
- **Exploitability / impact:** If validator allows unsafe extensions/content types or size too large, risk of disk exhaustion, malicious file hosting, or content-type confusion. Serving `/uploads` statically may expose uploaded files publicly if paths are predictable/known; current CV storage uses separate `cv-storage` path but static map exposes `uploads` root. Needs confirmation of validator rules and whether `/uploads` contains sensitive files.
- **Recommended remediation:** Enforce strict allowlist (extension + MIME + signature), max size at framework and app level (remove/limit `DisableRequestSizeLimit`), store outside web-served static path, authorize downloads (already authorized endpoint exists for CV), random names (already used), antivirus scanning if applicable.
- **Requires explicit approval:** No for code review; yes for storage/infra changes affecting deployed behavior.

### P2-SEC-07 — Auth token storage and CSRF tradeoffs (design review)
- **Severity:** Medium
- **Evidence:** `AuthService` stores access token and CSRF token in `sessionStorage` (`frontend/iranjob-web/src/app/auth/services/auth.service.ts:21-75, persists session). Refresh token is cookie-based (`AuthController.cs:56-58, 75-76, 89-95`) with CSRF validation on refresh/logout (`66-71, 84-89`). JWT bearer validation is strict on issuer/audience/lifetime/signing key (`ServiceCollectionExtensions.cs:87-104`, clock skew 30s).
- **Exploitability / impact:** Access token in sessionStorage is readable by XSS; impact bounded by short token lifetime but still material if XSS exists. CSRF double-submit pattern is present for refresh/logout, which is good.
- **Recommended remediation:** Maintain strong XSS defenses (CSP, Angular sanitization, dependency patching). Consider BFF/HttpOnly-cookie-only access token pattern only if architecture changes are planned. Ensure CSP/HTTPS/HSTS in production deployment.
- **Requires explicit approval:** Architectural changes require approval.

### P2-SEC-08 — Missing production HTTPS/HSTS enforcement in app pipeline (deployment-dependent)
- **Severity:** Medium
- **Evidence:** `Program.cs` shows `UseExceptionHandler()`, CORS, auth middleware via module, controllers, static files; no `UseHsts()`/`UseHttpsRedirection()` visible. Docker/ops docs mention HTTPS callback/proxy expectations.
- **Exploitability / impact:** If deployed without TLS termination enforcement, tokens/cookies may traverse insecure channels. Risk depends on reverse proxy configuration.
- **Recommended remediation:** Enforce HTTPS at edge/proxy and/or app (`UseHttpsRedirection`/HSTS) for production; ensure secure cookies and forwarded headers are correctly configured.
- **Requires explicit approval:** Yes for production/deployment config changes.

### P2-SEC-09 — Local build/config hygiene issues with security relevance
- **Severity:** Low
- **Evidence:** `nuget.config` previously contained missing local machine-specific source (fixed in workspace) — can break restore/reproducibility. `.gitignore` now ignores `.phase7-live-helper` and browser-profile files (lines 17-22) and `.env` (8-10), but no `.env.example` tracked and `appsettings.json` with real-looking secret remains tracked. Uploaded logo files exist under `src/Host/IranJob.Api/uploads/logos/` (workspace evidence from earlier scan).
- **Exploitability / impact:** Low direct exploitability; increases chance of secret leakage/misconfiguration.
- **Recommended remediation:** Keep `nuget.config` portable. Add `.env.example` and safe `appsettings` templates. Review whether `uploads/` artifacts should be tracked.
- **Requires explicit approval:** No for non-destructive repo hygiene; approval if deleting tracked assets.

## npm audit detail (read-only)

- **Command:** `npm audit --json` and `npm audit --omit=dev --json` (frontend/iranjob-web)
- **Production (`--omit=dev`):** 8 vulns total — 4 moderate, 4 high; direct prod deps affected: `@angular/common`, `@angular/compiler`, `@angular/core` (and related Angular runtime packages). Fixes reported by npm metadata require major upgrades (breaking) to Angular 22.x.
- **All deps (including dev):** 62 vulns total — 2 low, 35 moderate, 20 high, 5 critical; includes build/test tooling (`@angular-devkit/build-angular`, `@angular/cli`, `@angular/build`, vite/esbuild/webpack-dev-server/karma transitive chains).
- **No fixes applied.** No lockfile/package changes.

## Suggested execution order (approval-gated where noted)

1. **P0 (immediate, approval/coordination):** Revoke/rotate exposed DB credential and any sessions possibly exposed by `.phase7-live-helper` (owner/DBA action). Do not connect to DB from repo tooling.
2. **P0 (code/config):** Remove real DB connection string from tracked `appsettings.json`; switch local dev to user-secrets/env var; add placeholder/example config. (No prod secret rotation by agent.)
3. **P0 (git hygiene, approval):** After approval, deindex `.phase7-live-helper` (`git rm --cached -r .phase7-live-helper/`) and commit. Separately plan/approve history purge + force-push coordination.
4. **P0/P1:** Confirm registration role fix is merged/released and covered by integration tests (already present in workspace).
5. **P1:** Plan Angular dependency upgrade path (separate branch/PR), prioritize prod runtime advisories (`common/core/compiler`), run full tests/regression.
6. **P2:** Harden upload limits/validation/storage exposure; review `/uploads` static serving.
7. **P2:** Confirm production TLS/HSTS/CSP/reverse-proxy headers and cookie security.
8. **P2:** Add CI secret scanning + dependency scanning + pre-commit hooks.

## Constraints honored

- Audit only. No code/config changes except this report file.
- No secret values printed.
- No credential rotation, no git tracking changes, no history rewrite/force push.
- No DB connections/migrations.
- No dependency installs/updates/audit fixes.
- No production configuration changes.
