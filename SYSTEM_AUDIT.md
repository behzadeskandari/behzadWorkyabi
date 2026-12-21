# SYSTEM_AUDIT

Date: 2026-12-21 (local machine audit)  
Scope: `C:\behzad\behzadWorkyabi` (existing clone present)  
Auditor: automated agent (no destructive changes, no secrets printed)

## 1) Operating system & environment

| Item | Result |
|---|---|
| OS | Microsoft Windows 10 Enterprise, 10.0.19045 (build 19045), 64-bit |
| Shell | Windows PowerShell 5.1.19041.6456 |
| Current user admin | No (`IsAdmin=False`) |
| Execution policy (CurrentUser) | Undefined |
| Package managers | `winget` v1.30.320 available; `choco`/`scoop` not installed |
| Git repo | Yes (`origin` = https://github.com/behzadeskandari/behzadWorkyabi.git) |

## 2) Hardware

| Item | Result |
|---|---|
| CPU | 12th Gen Intel Core i7-12700 (12 cores / 20 logical processors), x64 |
| RAM | 15.75 GB |
| GPU | Intel(R) UHD Graphics 770 (driver 30.0.101.1371) |
| Disk C: | 123.43 GB free / 222.97 GB total (used 99.54 GB) |
| Disk D: | 931.35 GB free / 931.49 GB total |
| Disk F: | 0 GB (empty/unusable volume) |

**Assessment:** RAM and CPU are sufficient for .NET + Angular development. C: has enough free space for SDKs, Node, Docker images, and SQL Server container volumes, but disk should be monitored (Docker images/volumes can grow). Prefer storing Docker/WSL data on D: if Docker Desktop is installed.

## 3) Virtualization / container readiness

| Check | Result |
|---|---|
| Hyper-V feature query | Could not query (requires elevation) |
| WSL/VirtualMachinePlatform query | Could not query (requires elevation) |
| systeminfo virtualization | VM Monitor Mode Extensions: Yes; Virtualization Enabled In Firmware: Yes |
| WSL status | `wsl` command not available / not reporting a usable status |
| Docker | Not installed (`docker` not found; Docker Desktop not present) |

**Assessment:** Hardware virtualization appears enabled in firmware. Hyper-V/WSL feature state is unverified (non-admin session). Docker Desktop installation may require admin rights and WSL2/Hyper-V configuration.

## 4) Installed development tools (detected)

| Tool | Status | Version / Notes |
|---|---|---|
| Git | Installed | 2.56.1.windows.2 (`C:\Program Files\Git\cmd\git.exe`) |
| VS Code | Installed | 1.151.0/1.151.1 detected (`winget` list shows Microsoft.VisualStudioCode 1.151.1) |
| Python launcher | Stub only | `python` resolves to Microsoft Store alias; no usable Python runtime confirmed |
| .NET SDK | Missing | No `dotnet` on PATH; no `C:\Program Files\dotnet\dotnet.exe` |
| .NET runtimes | Not verified | No `dotnet` command available to list runtimes |
| Node.js | Missing | Not found |
| npm | Missing | Not found |
| Angular CLI (`ng`) | Missing | Not found |
| Docker Engine / Desktop | Missing | Not found |
| Docker Compose | Missing | Not found |
| SQL Server service | Not detected | No MSSQL/SQLSERVER services found |
| SSMS | Not detected | Common SSMS install paths not found |
| sqlcmd | Missing | Not found |
| Visual Studio (full) | Not detected | `vswhere` not found |

## 5) Project-required toolchain (from repo inspection)

| Component | Required by project | Evidence |
|---|---|---|
| .NET SDK | .NET 8 (`net8.0`) | `src/Host/IranJob.Api/IranJob.Api.csproj` TargetFramework `net8.0`; Docker uses `mcr.microsoft.com/dotnet/sdk:8.0` |
| Node.js | Compatible with Angular 19.1.x / Angular CLI 19.2.x | `frontend/iranjob-web/package.json` (`@angular/*` ^19.1.0, `@angular/cli` ^19.2.27); Docker uses `node:22-alpine` |
| npm | Yes | lockfile present (`frontend/iranjob-web/package-lock.json`) |
| Angular CLI | 19.x (local via npx or global) | package.json devDependency `@angular/cli` ^19.2.27 |
| SQL Server | SQL Server 2022 container or equivalent | `docker-compose.yml` uses `mcr.microsoft.com/mssql/server:2022-latest` |
| Docker + Compose | Recommended for SQL Server / optional full stack | `docker-compose.yml`, `docker/api/Dockerfile`, `docker/web/Dockerfile` |
| EF Core tools | Needed for controlled migrations (not startup auto-migrate in prod) | Migrations exist across modules; ops doc uses `dotnet ef database update` |

## 6) Missing tools

- .NET 8 SDK (required to restore/build/test/run API)
- Node.js LTS compatible with Angular 19 (required for frontend install/build/test)
- npm (bundled with Node.js)
- Angular CLI 19 (can be used via `npx ng`; global install optional)
- Docker Desktop / Docker Engine + Compose (recommended for SQL Server 2022 per project)
- SQL client tool (optional but useful): SSMS / Azure Data Studio / `sqlcmd` (not required if Docker + app health checks suffice)
- EF Core CLI (`dotnet-ef`) as a global/local tool (needed for manual migration workflow; optional for basic run if DB already migrated)

## 7) Version compatibility / recommendation

| Tool | Recommended version | Why |
|---|---|---|
| .NET SDK | 8.0.428 (latest 8.0 patch available via winget) | Matches `net8.0` projects and Docker SDK image family; avoids unsupported preview/9.x drift |
| Node.js | 22.x LTS (e.g. 22.24.0 LTS per winget) | Compatible with Angular 19; matches Docker `node:22-alpine`; safer than Node 26 for Angular 19 toolchain |
| npm | Bundled with selected Node 22 | Avoid separate npm version drift |
| Angular CLI | 19.2.x (use workspace version via `npx ng`) | Matches `package.json` (`^19.2.27`); no global install required |
| Docker Desktop | 4.x stable (winget `Docker.DockerDesktop`) | Needed for SQL Server container; requires admin/WSL2/Hyper-V enablement |
| SQL Server | Use existing Docker Compose SQL Server 2022 | Project already defines it; avoids installing local SQL Server instance on dev machine |

**Do not install:** Python (not required by project), extra SQL Server instances, global Angular CLI unless requested, Visual Studio full IDE (VS Code already present).

## 8) Recommended installation plan (no changes made)

> **No software was installed during this audit.** The following requires user confirmation before execution.

### Pre-check (manual/approval)
1. Confirm you can provide admin elevation if needed (Docker Desktop/.NET/Node installers may require it).
2. Confirm Docker Desktop is allowed on this machine (corporate policy) and whether WSL2/Hyper-V can be enabled.
3. Confirm preferred install location uses C: (default) and Docker data can be moved to D: later.

### Install (after approval)
1. Install .NET 8 SDK: `winget install --id Microsoft.DotNet.SDK.8 --exact --source winget`
2. Install Node.js 22 LTS: `winget install --id OpenJS.NodeJS.22 --exact --source winget`
3. Install Docker Desktop (only if approved + admin available): `winget install --id Docker.DockerDesktop --exact --source winget`
4. (Optional) Install EF tool after .NET SDK: `dotnet tool install --global dotnet-ef --version 8.*`
5. Verify: `dotnet --info`, `node -v`, `npm -v`, `docker --version`, `docker compose version`.

### Risk / permission notes
- This session is **not elevated**; winget installs may fail or prompt for elevation.
- Docker Desktop may require reboot and enabling Windows features (WSL2/VirtualMachinePlatform/Hyper-V) — **admin required**.
- No destructive actions should be taken (no disk repartition, no feature toggles, no credential rotation) without explicit approval.

## 9) Hardware / disk-space limitations

- 15.75 GB RAM is workable but tight when running Docker Desktop + SQL Server container + .NET API + Angular dev server simultaneously. Close heavy apps if builds are slow.
- C: has ~123 GB free now; sufficient for toolchain. Docker images/volumes can consume several GB; monitor `C:\Users\b.eskandari\AppData\Local\Docker` / WSL distro storage.
- No dedicated GPU acceleration needed; Intel UHD 770 is fine for this workload. 

## 10) Audit limitations

- Could not verify Hyper-V/WSL optional-feature state (elevation required).
- Could not build/run project because required SDK/runtime/node/docker are not installed.
- No software was installed and no system configuration was changed.