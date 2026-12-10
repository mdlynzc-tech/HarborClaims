# Harbor Claims

A fictional **local-only** claims management assessment for claimants, claims officers and managers. Angular + ASP.NET Core + SQLite. No proprietary branding, real policy validation, real payments, real email/SMS or public deployment. This is a demonstrable prototype, not a production insurance system.

## Delivery status

The complete **working tree** contains the functioning application, startup correction, 46 passing backend integration cases and Angular interfaces. The environment reported safety-policy notices after successful migration/commit and test commands. Those operations were not repeated after the notice; additional Git writes/backend reruns require policy clearance.

**Two meaningful Git commits exist, but HEAD is not the complete final application.** The startup tracking correction, integration tests, Angular UI and final documentation are still uncommitted. Use the complete current working directory, not `git checkout HEAD` or an export of HEAD. ZIP packaging was also blocked by the environment's security policy; **no source ZIP was created**, and no alternative packaging method was attempted. Git finalization and packaging are PARTIAL, and clean-machine reproduction has not been verified. See [verification](docs/VERIFICATION.md) for the honest assessment.

## Features

- JWT bearer login with ASP.NET Core Identity salted password hashes and persisted account/role validation.
- Claimant-owned submission, tracking and information responses.
- Officer incoming queue, conditional self-assignment, assessment, information requests, immutable approval/rejection and simulated settlement.
- Manager read-only overview, full claims register, team workload, processing-time statistics, per-currency exposure and audit view.
- Transactional business records, status history and audit entries; optimistic concurrency and conditional assignment.
- Channel-backed BackgroundService with visible simulated notification receipts.
- SQLite foreign keys, indexes, monetary check constraints and committed EF Core migration files.
- Lazy Angular routes, reactive forms, route guards, API-only bearer interceptor, loading/error/empty states and responsive layout.

## Architecture and stack

Modular monolith: API -> Infrastructure -> Application -> Domain. Controllers are thin; focused service interfaces and DTOs separate HTTP from persistence-aware use cases. No generic repository or microservices. [Architecture details](docs/ARCHITECTURE.md).

Verified environment: .NET SDK 10.0.301; Node 22.23.4; npm 10.9.9; Angular CLI 22.3.1/core 22.3.3; TypeScript 6.0.x. Framework packages and EF tooling are pinned to 10.0.16; Swashbuckle 11.0.1; xUnit 2.9.3. npm dependencies are locked in package-lock.json. A vulnerable transitive cryptography package was explicitly upgraded to patched 10.0.16.

```text
backend/ClaimsManagement.Api/            Controllers, JWT, exception handler, composition
backend/ClaimsManagement.Application/    DTOs and focused service interfaces
backend/ClaimsManagement.Domain/         Entities, enums and financial/workflow rules
backend/ClaimsManagement.Infrastructure/ EF persistence, use cases, seed and worker
backend/ClaimsManagement.Tests/          xUnit + WebApplicationFactory + real SQLite
frontend/src/app/core/                  Auth, API service, guard and interceptor
frontend/src/app/shared/                Types, icons, status badges and claims table
frontend/src/app/features/              Claimant, officer, manager and claim detail views
```

## Prerequisites

- .NET **10 SDK** (not runtime alone).
- Node supported by Angular 22: the verified Node 22.23.4 satisfies ^22.22.3; npm 10.9.9.
- Access to NuGet/npm for initial dependency restoration.
- Available local ports 5099 and 4200.

All commands below run from the repository root. No Docker, Kafka, paid services or cloud accounts are needed. Do not publish this assessment.

## Installation

```bash
dotnet restore HarborClaims.sln
dotnet tool restore
npm --prefix frontend ci
```

### Configure a development-only JWT key

There is **no signing key in the repository**. Generate your own key in Windows PowerShell:

```powershell
$bytes = New-Object byte[] 48
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$key = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Jwt:Key" $key --project backend/ClaimsManagement.Api
$rng.Dispose()
```

The project already has a UserSecretsId; no additional init is needed. Alternatively supply your generated key through `Jwt__Key` in the local environment. Minimum 32 UTF-8 bytes. Do not commit, log or reuse it in production. Keep it for the duration of your demo; replacing it invalidates existing tokens.

## Run the backend

In terminal 1:

```bash
dotnet run --project backend/ClaimsManagement.Api --launch-profile http
```

- API: `http://127.0.0.1:5099/api`
- Health: `http://127.0.0.1:5099/health`
- Swagger UI: `http://127.0.0.1:5099/swagger`
- OpenAPI JSON: `http://127.0.0.1:5099/swagger/v1/swagger.json`

Startup automatically applies the included EF migrations, creates `backend/ClaimsManagement.Api/harborclaims.db` and seeds fictional demo accounts plus **eight synthetic claims** covering all stages. The API is restricted to Development/Testing and binds loopback only. HTTP is deliberate for the local demo; production transport/security is out of scope.

For Swagger, call `/api/auth/login`, then paste the returned accessToken into **Authorize**. Never paste a real production token.

### Database setup and alternatives

The migration source is under `backend/ClaimsManagement.Infrastructure/Persistence/Migrations`. SQLite is created locally; no database file is committed or packaged. EF checks migrations on each startup.

Optional manual migration command, after local key configuration:

```bash
dotnet ef database update --project backend/ClaimsManagement.Infrastructure --startup-project backend/ClaimsManagement.Api
```

To use another local database, set `Database__Path` to its absolute path before startup. Set `Seed__Claims=false` to create demo accounts without demo claims. To start a fresh demo, choose a new database filename rather than deleting existing data. Seeding is sequential and is not automatically resumed after an interrupted partial seed.

## Run Angular

In terminal 2:

```bash
npm --prefix frontend start
```

Open **http://127.0.0.1:4200**. The dev server binds 127.0.0.1 and proxies `/api/**` to port 5099. Relative URLs avoid frontend secrets and work through this configured proxy. Do not use an unconfigured `ng serve`; use the provided npm start command.

```bash
npm --prefix frontend run typecheck
npm --prefix frontend run build
```

The production bundle is generated in `frontend/dist/harbor-claims/browser`; this verifies compilation, not deployment. The supported local demonstration uses the Angular dev server/proxy.

## Demo accounts

All three use the deliberately public fictional local password **`Demo!Claims2026`**:

| Role | Email | Fictional name |
|---|---|---|
| Claimant | claimant@harbor.example | Avery Chen |
| Claims officer | officer@harbor.example | Jordan Lee |
| Manager | manager@harbor.example | Morgan Ellis |

Passwords are hashed in SQLite, not stored in plaintext. These credentials are only the documented seed credentials and must never be reused for real accounts. Login-page shortcuts call the actual backend login endpoint; they do not switch frontend roles.

JWTs last 30 minutes and stay in browser memory. Page reload signs you out. Logout clears client state but does not revoke an already issued JWT; backend account/role revalidation is not a full token revocation mechanism.

## Tests and actual results

```bash
dotnet test HarborClaims.sln
```

Optional result file:

```bash
dotnet test HarborClaims.sln --logger "trx;LogFileName=backend-tests.trx" --results-directory backend/ClaimsManagement.Tests/TestResults
```

Recorded execution: **46 cases passed, zero failed, zero skipped**. Cases use isolated SQLite files with actual migrations, real JWTs and WebApplicationFactory. Coverage includes all roles; invalid/expired/signature/issuer/audience/forged-role tokens; ownership; simultaneous assignment; invalid transitions and rollback; information requests/responses; assessment money; immutable decisions; rejection/settlement; exact minor-unit persistence; latest-assessment, disjoint-state and per-currency liability; audit; OpenAPI; real worker execution; and seeded-startup regression.

The test database files are isolated from the demo database and cleaned up by the test factory. There is no frontend unit/e2e runner configured. Strict TypeScript compilation, Angular production build and an actual browser-driven three-role walkthrough were executed. Screenshots and exact verification scope are documented in [VERIFICATION.md](docs/VERIFICATION.md). Further backend reruns in this session are paused at the safety-policy boundary.

## Key design decisions

### Lifecycle and permissions

```text
Submitted -> UnderReview -> UnderAssessment -> Approved -> Settled
                               |-> Rejected
UnderReview / UnderAssessment -> InformationRequested -> recorded return stage
```

There is no arbitrary status-update endpoint. Only the assigned officer can mutate a claim; only its claimant can respond. Unassigned officers see queue summaries, not claimant detail. Managers can read reports/details/audit but cannot override officer commands. One open information request and one final decision/settlement per claim. Decisions require assessment and a reason; approval requires a positive recommendation <= liability. Settlement records the snapshotted approved amount.

### Money and reporting

C# uses decimal; SQLite stores exact integer minor units through EF conversion. Supported currencies SGD/AUD/USD all use two decimals. Reject negative/out-of-range values or excess fractional digits rather than rounding. Maximum amount: 100,000,000 currency units. Incident dates are calendar-only DateOnly values; event/audit timestamps are UTC.

- Estimated unresolved exposure: latest assessed liability, or submitted estimate if unassessed, for Submitted/UnderReview/InformationRequested/UnderAssessment.
- Approved unpaid liability: approved decision amount for Approved only.
- Rejected and Settled contribute neither. Categories never overlap; currencies are never added together.
- Processing performance: elapsed UTC submission-to-final-decision hours, including claimant waiting time, attributed to deciding officer; include sample count and null when no data.
- Workload outstanding means pre-decision; completed means approved/rejected/settled. Awaiting officer includes approved claims awaiting settlement; awaiting settlement is a separate explanatory count, not another total to add.

### REST, audit and secondary events

REST returns immediate command outcomes. Claim changes, business records, history and audit commit together. Assignment is conditional and unique; version tokens protect stale updates. Completed tracking is cleared before response reads to avoid stale data during sequential seeding.

The API publishes best-effort events after commit through IEventPublisher. A Channel-backed BackgroundService persists simulated notification receipts visible in claim details. No real email/SMS is sent. Queue overflow, restarts or processing failures can lose notifications; receipts are not an outbox. Kafka infrastructure was deliberately excluded to protect the timebox. Production improvement: transactional outbox, durable broker, retries/dead-letter handling and idempotent consumers.

Audit records have no ordinary edit/delete endpoints. They are not a cryptographically tamper-proof external store. No passwords or JWTs are recorded.

## Five-minute technical walkthrough

1. Claimant shortcut performs real login. Submit a fictional motor/property claim and inspect its timeline.
2. Sign out, log in as officer, pick up the incoming claim and request information.
3. Sign out, log in as claimant, open the same claim and respond. Its previous stage is restored.
4. Officer assesses, records approval with a reason, then records simulated settlement. Demonstrate rejected claims remain non-settleable.
5. Manager views all claims, currency-separated exposure, workload and audit. Open details to verify manager read-only access.
6. Expand background processing on claim detail and refresh to inspect processed receipts. Explain restart loss/outbox trade-off.
7. Explain the 46 SQLite integration cases, startup tracking bug/fix and the honest Git finalization limitation.

## Known limitations and future improvements

- No document upload/download, registration, password reset, MFA, refresh tokens or token revocation list.
- No underwriting, deductible, currency conversion, approval authority rules or real payment integrations.
- No durable events, distributed workers or high-throughput database guarantees; reports load small prototype datasets in memory.
- Separate manager report requests are individually consistent but are not a single cross-report snapshot.
- No configured frontend unit/e2e suite or independently verified clean-machine run.
- Final working changes are uncommitted due the recorded policy boundary. After clearance, review/commit the startup fix and tests, frontend, then final documentation; do not invent history or bypass hooks.
- Production would need stronger audit storage, HTTPS, deployment configuration, operational monitoring, durable messaging, secure evidence storage and expanded security testing.

See [AI working journal](AI_WORKING_JOURNAL.md) for actual decisions, rejected alternatives, issues and resolutions. All demonstration data is synthetic. No public hosting was performed.
