# SECURITY_AUDIT

Date: 2026-12-21  
Scope: local workspace `C:\behzad\behzadWorkyabi` (source + git metadata inspection only)  
**No secrets were printed. No credentials/tokens were used. No git history was rewritten.**

## Severity summary

| Severity | Finding |
|---|---|
| **P0 / Critical** | `.phase7-live-helper/` Edge/Chromium browser profile is tracked in Git (172 tracked files) and includes sensitive artifacts (`Login Data`, `Cookies`, `Local State`, history, preferences, etc.). |
| **P0 / Critical** | `src/Host/IranJob.Api/appsettings.json` contains a real-looking SQL Server connection string (external IP, DB name, username, password). This is committed config and must be treated as exposed. |
| **P0 / Critical** | `AuthController.Register` hardcodes role `"SuperAdmin"` instead of using the caller-selected/public role; this can allow privilege escalation if reachable. |
| **P1 / High** | Production hardening exists (`ProductionConfigurationValidator`), but base `appsettings.json` still carries unsafe/default-like secret-bearing values and a non-local DB endpoint. |
| **P1 / High** | Uploaded logo files exist under `src/Host/IranJob.Api/uploads/logos/` in repo workspace (binary assets; verify whether intended). |
| **P2 / Medium** | `.gitignore` ignores `.env` but does **not** ignore `.phase7-live-helper/` or similar browser-profile dumps. |
| **P2 / Medium** | No `.github/workflows` detected; no automated secret scanning/CI gate visible in repo. |

## 1) `.phase7-live-helper/` investigation (HIGH PRIORITY)

### Evidence (paths/counts only)
- Folder exists: `C:\behzad\behzadWorkyabi\.phase7-live-helper\edge-profile\...`
- Tracked by Git: **yes** (`git ls-files -- ".phase7-live-helper"` returned 172 files)
- Not ignored: `git check-ignore -v .phase7-live-helper` returned no ignore rule
- Git history contains it: commits include `.phase7-live-helper/*` (observed in `git log --all --name-only -- .phase7-live-helper`)

### Sensitive artifacts observed (examples; contents not inspected)
- `Default/Login Data`, `Default/Login Data For Account` (+ journals)
- `Default/Network/Cookies` (+ journal)
- `Local State`
- `History`, `Preferences`, `Shortcuts`, `Top Sites`, etc.

### Risk
This is a browser profile dump. Even without opening DB contents, these file types can contain session cookies/tokens, saved login metadata, and browsing history. Treat as **credential/session exposure**.

### Required actions (approval required before destructive/history changes)
1. **Immediately assume compromise** of any accounts used in that browser profile; revoke sessions / rotate passwords / invalidate tokens for affected accounts (manual, by owner).
2. Remove `.phase7-live-helper/` from source control (index) and add to `.gitignore` (safe working-tree change) — *can be done after approval*.
3. Do **not** rewrite Git history automatically. Coordinate an approved history-purge plan (e.g., `git filter-repo`/BFG) because secrets remain in git history and clones/forks.
4. After purge, force-push only with explicit approval and notify collaborators to re-clone.
5. Add preventive controls: pre-commit secret scan, CI secret scan, block browser profile paths.

## 2) Secrets / credentials in tracked config

### Findings
- `src/Host/IranJob.Api/appsettings.json` contains a hard-coded `ConnectionStrings:DefaultConnection` value with an external server IP, DB name `Karyabi2`, user `sa`, and a password value. **This must be treated as exposed/compromised.**
- `appsettings.Development.json` only sets `ApplyMigrationsOnStartup` and CORS; it does not remove the base connection string risk.
- `appsettings.Testing.json` contains test-only JWT key/rate-limit settings (clearly marked test; lower risk but should remain non-production).
- Docker compose correctly expects secrets via environment variables (`IRANJOB_DB_CONNECTION_STRING`, `IRANJOB_JWT_SIGNING_KEY`, etc.).
- `.gitignore` includes `.env` and `.env.*` (good) but there is no `.env.example` file in repo.

### Required actions
1. **Rotate/revoke exposed DB credential immediately** (DBA/owner action). Do not reuse it.
2. Move local DB connection to user-secrets or environment variables; keep `appsettings.json` free of real credentials.
3. Replace committed connection string with placeholder/local-safe default (or empty) and document setup.
4. Audit DB server access logs for suspicious use (owner action).
5. If this repo was ever shared publicly, treat the credential as fully compromised.

## 3) Auth/security code findings

### Critical: registration role escalation
- `src/Modules/Identity/IranJob.Modules.Identity.Presentation/Controllers/AuthController.cs` passes `"SuperAdmin"` to `RegisterAsync(...)` (line shows hardcoded value), ignoring the requested role.
- Impact: public registration endpoint may create SuperAdmin accounts (severe privilege escalation). Also conflicts with documented rule that public registration allows only Candidate/Employer.
- Remediation: pass `request.Role` (or map DTO role safely) and enforce allowlist (`Candidate`/`Employer`) in validator/service; add/adjust integration tests.

### Positive controls observed
- JWT bearer configured; auth middleware used via Identity module.
- Refresh-token cookie/CSRF design documented and implemented (per docs/code structure).
- Rate limiting configured for auth endpoints.
- Production config validator blocks placeholder JWT key, placeholder DB password patterns, open CORS, startup migrations in prod, and invalid payment config.

### Gaps / verify
- No evidence of committed `.env` files (none found). 
- `uploads/logos` files exist in API folder; confirm they are intended sample assets and contain no sensitive data.
- No CI secret scanning workflow detected.

## 4) Remediation plan (safe order)

### P0 (today, before further dev/testing)
- Revoke/rotate any credentials/sessions possibly exposed via `.phase7-live-helper/`.
- Rotate SQL credential referenced by `appsettings.json`; remove secret from config.
- Fix registration role-escalation bug before running/demoing API.
- Add `.phase7-live-helper/` and browser-profile patterns to `.gitignore`.

### P1
- Purge secrets/sensitive files from git history (approved operation only).
- Add secret scanning (pre-commit + CI) and repo policy.
- Add `.env.example` / `appsettings.Development.example.json` with placeholders only.
- Review logs/docs for other secrets (no live tokens found by pattern scan, but manual review still needed).

### P2
- Security review for file upload paths, authZ on all endpoints, admin/payment flows, and CORS/CSRF in deployed topology.

## 5) What was NOT done (safety)
- Did not open browser DBs/cookies to extract or use sessions.
- Did not print secret values.
- Did not delete `.phase7-live-helper/` or rewrite git history.
- Did not rotate credentials.
- Did not run the app against the configured external DB.
