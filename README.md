# Breakdown Machine & KYT Maintenance Management API

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![EF Core](https://img.shields.io/badge/EF%20Core-10.0-512BD4?style=flat-square)
![SQL Server](https://img.shields.io/badge/SQL%20Server-Database-CC2927?style=flat-square&logo=microsoftsqlserver&logoColor=white)
![Auth](https://img.shields.io/badge/Auth-JWT%20%2B%20Refresh%20Rotation-000000?style=flat-square&logo=jsonwebtokens&logoColor=white)
![OpenAPI](https://img.shields.io/badge/Swagger-OpenAPI%203.0-85EA2D?style=flat-square&logo=swagger&logoColor=black)

An enterprise-grade **RESTful Web API** built with **ASP.NET Core (.NET 10)** and **Entity Framework Core** to digitize and govern end-to-end industrial machine breakdown workflows, **KYT (*Kiken Yochi Training* / Hazard Prediction)** safety approvals, repair execution tracking, KPI analytics, and Excel compliance reporting.

---

## Table of Contents

- [Overview](#overview)
- [Engineering & Architectural Highlights](#engineering--architectural-highlights)
- [Machine & Maintenance Lifecycle](#machine--maintenance-lifecycle)
- [Role-Based Access Control (RBAC)](#role-based-access-control-rbac)
- [Project Structure](#project-structure)
- [API Endpoints Overview](#api-endpoints-overview)
- [Getting Started](#getting-started)
- [Demo Credentials](#demo-credentials)
- [Load Testing & Data Seeding](#load-testing--data-seeding)
- [Standardized Error Responses](#standardized-error-responses)

---

## Overview

In manufacturing environments, uncoordinated communication between **Production** and **Maintenance** teams leads to prolonged machine downtime, bypassed safety checks, and fragmented audit trails.

This backend system enforces a **strict, state-driven maintenance pipeline** across departments and production lines:
1. **Production Leaders** report machine breakdowns in real time on their assigned production lines.
2. **Production Managers** validate reports and schedule repair windows.
3. **Maintenance Leaders** conduct **KYT (Hazard Prediction & Control)** assessments across three operational phases (*Preparation*, *Main Execution*, *Confirmation*) and assign technicians.
4. **Maintenance Managers** review and approve KYT safety compliance before physical repair begins.
5. **System Analytics & Exports** automatically compute **MTTR** (technician repair duration vs. total downtime), monitor live machine health distribution, dispatch event-driven notifications, and export formatted `.xlsx` audit reports.

---

## Engineering & Architectural Highlights

- **Clean Layered Architecture**: Strict separation of concerns across `Controllers` → `Services` → `Repositories` → `Entities`, decoupled via explicit `Interfaces`, request/response `Dtos`, and reusable `Expression<Func<TEntity, TDto>>` query projections (`Mappings/`) to prevent over-fetching.
- **JWT Security with Refresh Token Rotation & Replay Detection**:
  - Short-lived `HS256` JWT access tokens enriched with custom domain claims (`department_id`, `line_id`, `role`).
  - Cryptographically random refresh tokens stored as **SHA-256 hashes** with single-use rotation (`ReplacedByTokenHash`). Reusing a revoked token triggers automatic revocation of all active sessions for that user.
  - **Dual-Client Delivery**: Supports both mobile/API clients (JSON token payload) and web SPAs via the `X-Client-Type: web` header (automatically binds refresh tokens to `HttpOnly`, `Secure`, `SameSite=Strict` cookies).
- **Binary-Encoded Keyset (Cursor) Pagination**:
  - High-volume transactional feeds (`DamageReports`, `RepairSchedules`, `KYTReports`, `RepairLogs`, `Notifications`) use custom URL-safe Base64 binary cursors (`1-byte version + 8-byte UTC ticks + 4-byte ID`) via `CursorCodec` to guarantee $O(1)$ seek performance instead of slow `OFFSET` scans.
  - Master data endpoints use standard offset pagination (`PagedResponse<T>`).
- **SQL Server Performance Tuning**:
  - Database connection pooling (`AddDbContextPool`), read-only `.AsNoTracking()` queries, and composite covering indexes with `INCLUDE` columns tailored to dashboard aggregations and cursor queries.
- **Timezone-Normalized KPI Analytics (`UTC+7` / WIB)**:
  - Stores all timestamps in UTC while dynamically computing local-time dashboard buckets (`Hour`, `Day`, `Week`, `Month`) via `DashboardWindowCalculator` and `TimeRangeResolver`.
- **Automated Excel Compliance Reporting**:
  - Generates styled, 23-column `.xlsx` maintenance and KYT audit workbooks on the fly using **ClosedXML** (`MaintenanceExcelBuilder`).
- **Observability & RFC 7807 Error Handling**:
  - Centralized `GlobalExceptionHandler` maps domain exceptions to standardized `ProblemDetails` payloads tagged with `traceId`, paired with `/health` EF Core readiness checks and HTTPS response compression.

---

## Machine & Maintenance Lifecycle

Every breakdown incident governs the state of its target `Machine` (`MachineStatuses`) and triggers targeted `Notification` records at each transition:

```mermaid
stateDiagram-v2
    [*] --> Operasional
    Operasional --> Rusak : LeaderProduction creates DamageReport
    Rusak --> Operasional : ManagerProduction rejects DamageReport
    Rusak --> Pending : ManagerProduction creates RepairSchedule
    Pending --> Rusak : LeaderMaintenance rejects RepairSchedule
    Pending --> Pemeriksaan : LeaderMaintenance submits KYTReport
    Pemeriksaan --> Rusak : LeaderMaintenance rejects Schedule (after KYT rejection)
    Pemeriksaan --> Perbaikan : ManagerMaintenance approves KYTReport (creates RepairLog)
    Perbaikan --> Operasional : LeaderMaintenance completes RepairLog
```

| Machine Status | Meaning | Next Triggering Action |
| :--- | :--- | :--- |
| **`Operasional`** | Healthy and running in production | `POST /api/v1/damage-reports` |
| **`Rusak`** | Breakdown reported; awaiting production review | `POST /api/v1/repair-schedules` (or `/reject`) |
| **`Pending`** | Repair scheduled; awaiting maintenance KYT | `POST /api/v1/kyt-reports` (or `/reject`) |
| **`Pemeriksaan`** | KYT hazard analysis submitted; awaiting safety sign-off | `POST /api/v1/kyt-reports/{id}/approve` (or `/reject`) |
| **`Perbaikan`** | Active repair in progress (`RepairLog` timer running) | `POST /api/v1/repair-logs/{id}/complete` |

---

## Role-Based Access Control (RBAC)

Access is enforced through **9 ASP.NET Core Authorization Policies** (`AuthPolicies`) combined with row-level **Department** and **Production Line** scoping inside the service layer:

| Role | Data Scope | Key Permissions |
| :--- | :--- | :--- |
| **`SuperAdmin`** | Global | Verify/approve newly registered accounts (`IsVerified`), assign roles/departments/lines, manage users & technicians, full master data CRUD |
| **`Admin`** | Global | Manage master data (`Departments`, `Lines`, `Machines` and multi-line assignments) |
| **`LeaderProduction`** | Assigned Department & Line | Submit breakdown reports (`DamageReports`), monitor line schedules and machine statuses |
| **`ManagerProduction`** | Assigned Department | Validate or reject breakdown reports, create repair schedules (`RepairSchedules`) |
| **`LeaderMaintenance`** | Assigned Department | Approve/reject repair schedules, create/edit/delete `KYTReports`, assign technicians, mark `RepairLogs` complete |
| **`ManagerMaintenance`** | Assigned Department | Approve/reject `KYTReports`, export `.xlsx` department maintenance audit reports (`MaintenanceExports`) |
| **`Technician`** | Assigned Department | Operational field personnel entity linked to `KYTReports` (no login credentials required) |

---

## Project Structure

```text
BreakdwonMachine/
├── Controllers/                 # Versioned REST endpoints (/api/v1/...)
├── Data/
│   ├── Configurations/          # EF Core Fluent API entity mappings & covering indexes
│   ├── Migrations/              # SQL Server schema migrations
│   ├── AppDbContext.cs          # DbContext with assembly-scanned configurations
│   └── DbSeeder.cs              # Idempotent development/testing seed data
├── Dtos/                        # Request/Response models & DataAnnotations validation
├── Entities/                    # Domain models, roles, status & notification constants
├── Exceptions/                  # Typed domain exceptions (400, 401, 403, 404, 409)
├── Extensions/                  # DI registration, JWT/RBAC policies & middleware pipeline
├── Handlers/                    # GlobalExceptionHandler (RFC 7807 ProblemDetails)
├── Interfaces/                  # Service & Repository contracts
├── Mappings/                    # Compiled LINQ projection expressions
├── Options/                     # Strongly-typed configuration with startup validation
├── Repositories/                # EF Core data access, cursor filtering & conflict handling
├── Services/                    # Business rules, state transitions, Excel builder & JWT
├── Testing/DataGenerators/      # Batch-safe load test data generator & cleanup utilities
├── appsettings.json             # Base configuration (UTC+7 offset, query & dashboard limits)
├── appsettings.Development.json # Local SQL Express & JWT dev settings
├── appsettings.Testing.json     # Benchmark & dummy generator parameters
└── Program.cs                   # Application entry point
```

---

## API Endpoints Overview

All endpoints are prefixed with `/api/v1` and documented interactively via Swagger UI at `/swagger`.

### Authentication & User Management
| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/auth/departments` & `/auth/lines` | Public | Lookup departments/lines for self-registration |
| `POST` | `/auth/register` | Public | Self-register account (pending `SuperAdmin` verification) |
| `POST` | `/auth/login` | Public | Authenticate and issue JWT + Refresh Token |
| `POST` | `/auth/refresh` | Public | Rotate refresh token and issue new access token |
| `POST` | `/auth/logout` | Public | Revoke refresh token and clear auth cookie |
| `GET` | `/users/me` | Verified User | Retrieve current authenticated user profile |
| `PUT` | `/users/{id}/approval` | `SuperAdmin` | Verify/deactivate accounts and update role/department/line |
| `CRUD` | `/users/technicians` | `SuperAdmin` (Write) | Manage maintenance technicians per department |

### Master Data
| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `CRUD` | `/departments` | Read: All Verified / Write: `Admin+` | Manage organizational departments |
| `CRUD` | `/lines` | Read: Scoped / Write: `Admin+` | Manage production lines under departments |
| `CRUD` | `/machines` | Read: Scoped / Write: `Admin+` | Manage machines and many-to-many line assignments |

### Maintenance Workflow & Notifications
| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/damage-reports` | Prod / Maint | Cursor-paginated breakdown reports with search & date filters |
| `POST` | `/damage-reports` | `LeaderProduction` | Report a machine breakdown (sets machine to `Rusak`) |
| `POST` | `/damage-reports/{id}/reject` | `ManagerProduction` | Reject invalid report (restores machine to `Operasional`) |
| `POST` | `/repair-schedules` | `ManagerProduction` | Schedule repair & approve report (sets machine to `Pending`) |
| `POST` | `/repair-schedules/{id}/reject` | `LeaderMaintenance` | Reject schedule (reverts machine to `Rusak`) |
| `CRUD` | `/kyt-reports` | `LeaderMaintenance` | Create, update, or delete KYT hazard prediction forms |
| `POST` | `/kyt-reports/{id}/approve` | `ManagerMaintenance` | Approve KYT, create `RepairLog`, set machine to `Perbaikan` |
| `POST` | `/kyt-reports/{id}/reject` | `ManagerMaintenance` | Reject KYT with reason for revision |
| `POST` | `/repair-logs/{id}/complete` | `LeaderMaintenance` | Complete repair, stop timer, restore machine to `Operasional` |
| `GET` | `/notifications` | Verified User | Cursor-paginated user notifications + `/unread-count` & `/read-all` |

### Analytics & Reporting
| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/dashboard/machine-status` | Verified User | Real-time machine counts across all 5 statuses |
| `GET` | `/dashboard/breakdown-trend` | Verified User | Time-series breakdown trend (`Today`, `Last7Days`, `LastMonth`, `Last6Months`, `LastYear`) |
| `GET` | `/dashboard/breakdown-by-line` | Verified User | Top production lines ranked by breakdown count |
| `GET` | `/dashboard/repair-technician` | Verified User | Top machines by actual technician repair hours (KYT approval → completion) |
| `GET` | `/dashboard/repair-total` | Verified User | Top machines by total downtime hours (reported → completion) |
| `GET` | `/maintenance-exports` | `ManagerMaintenance` | Download styled `.xlsx` report (`?start_date=YYYY-MM-DD&end_date=YYYY-MM-DD`) |
| `GET` | `/health` | Public | Application & SQL Server database health check |

---