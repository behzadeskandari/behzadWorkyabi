# DEVELOPMENT_SETUP

Date: 2026-12-21  
Status: **NOT COMPLETED (no installations performed)**

## Why nothing was installed
- Per instructions: "Do not assume anything is installed... Before installing software, explain what will be installed and why."
- Current session is **not Administrator** (`IsAdmin=False`). `winget` is available, but .NET/Node/Docker installers may require elevation; Docker Desktop may also require enabling Windows features (WSL2/VirtualMachinePlatform/Hyper-V) and a reboot.
- No system configuration or software installation was performed.

## Required toolchain (based on actual repo inspection)

| Tool | Required version (evidence) | Recommended install |
|---|---|---|
| .NET SDK | .NET 8 / `net8.0` (`src/Host/IranJob.Api/IranJob.Api.csproj`, Docker `dotnet/sdk:8.0`) | `Microsoft.DotNet.SDK.8` (winget shows 8.0.428) |
| Node.js | Compatible with Angular 19 (`@angular/*` 19.1.x, CLI 19.2.27); Docker uses `node:22-alpine` | `OpenJS.NodeJS.22` (LTS, winget shows 22.24.0) |
| npm | Required (lockfile present) | Bundled with Node 22 |
| Angular CLI | Workspace uses `@angular/cli@^19.2.27` | Prefer `npx ng ...` (no global install needed) |
| Docker Desktop + Compose | `docker-compose.yml` uses SQL Server 2022 + optional full stack | `Docker.DockerDesktop` (only if approved; admin likely required) |
| SQL Server | Project expects SQL Server (Docker compose service `mcr.microsoft.com/mssql/server:2022-latest`) | Prefer Docker Compose SQL Server (no local SQL Server install) |
| EF Core CLI | Migrations exist across modules; ops docs use `dotnet ef database update` | After SDK install: `dotnet tool install --global dotnet-ef --version 8.*` (optional) |

## Proposed installation plan (needs your confirmation)

### Safe/normal dev installs (may require elevation prompt)
1. **.NET 8 SDK** — required to restore/build/test/run API.
   - Command: `winget install --id Microsoft.DotNet.SDK.8 --exact --source winget --accept-package-agreements --accept-source-agreements`
2. **Node.js 22 LTS** — required for Angular 19 frontend install/build/test.
   - Command: `winget install --id OpenJS.NodeJS.22 --exact --source winget --accept-package-agreements --accept-source-agreements`
3. **EF Core tool (optional, after .NET install)** — for controlled migration commands.
   - Command: `dotnet tool install --global dotnet-ef --version 8.*`

### Higher-risk / admin-dependent (ASK APPROVAL BEFORE RUNNING)
4. **Docker Desktop** — needed for recommended SQL Server 2022 container workflow.
   - Command: `winget install --id Docker.DockerDesktop --exact --source winget --accept-package-agreements --accept-source-agreements`
   - Risks/requirements: admin rights, possible WSL2/Hyper-V/VirtualMachinePlatform enablement, reboot/logoff, significant disk usage on C:. Confirm corporate policy allows Docker Desktop.

### Explicitly NOT recommended now
- Do not install Python (not required).
- Do not install local SQL Server Express/Developer if Docker SQL Server will be used (avoid multiple instances).
- Do not install global Angular CLI (use `npx` / local devDependency).
- Do not install Visual Studio (VS Code already present).

## Post-install verification commands (to run after approval/install)
```powershell
dotnet --info
dotnet --list-sdks
node -v
npm -v
npx ng version
docker --version
docker compose version
dotnet ef --version   # if installed
```

## Project configuration notes discovered (for later setup)
- API dev URL: `http://localhost:5158` (launch settings / README / frontend dev environment).
- Frontend dev URL: `http://localhost:4200`.
- Docker compose expects env vars (no secrets committed to compose): `MSSQL_SA_PASSWORD`, `IRANJOB_DB_CONNECTION_STRING`, `IRANJOB_JWT_SIGNING_KEY`, `CORS_ALLOWED_ORIGIN`, `PAYMENT_PUBLISH_FEE_AMOUNT`, `ZARINPAL_SANDBOX`, etc.
- **Important:** `src/Host/IranJob.Api/appsettings.json` currently contains a real-looking DB connection string (includes IP/user/password). Do not use/copy it into logs; prefer env vars/user-secrets. See `SECURITY_AUDIT.md`.
- Production config validator blocks startup migrations in Production and requires explicit secrets/CORS/payment settings.

## Remaining manual steps
- Obtain admin approval/elevation for installs (especially Docker).
- Decide DB path: Docker SQL Server (preferred) vs existing SQL Server instance.
- Provide local development secrets via environment variables or .NET user-secrets (do NOT commit): connection string, JWT signing key (>=32 bytes), payment settings if testing payments.
- After tools installed: restore/build/test using commands in `DEVELOPMENT.md` (but see security blockers before running with current appsettings).
