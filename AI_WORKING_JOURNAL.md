# AI working journal

All decisions below are AI implementation decisions within the plan explicitly approved by the user. No separate human approvals are implied. Data and identities are fictional. Local-only assessment; not production-ready.

## Entry 01 - Approval and architecture
- Request: implement the supplied assessment, first propose an architecture and wait.
- Proposal: Angular + ASP.NET Core + SQLite modular monolith, JWT, audited commands, in-process events and xUnit integration tests.
- Human action: user replied "approved" to the Phase 1 plan and its assumptions.
- Accepted: local-only deployment, managers read-only, SGD/AUD/USD, simulated settlement, evidence uploads optional.
- Rejected alternatives: microservices, Kafka infrastructure, frontend-only role switching and public hosting would contradict the approved constraints; these were not fabricated AI suggestions.

## Entry 02 - Environment and scope
- Implementation start: 2026-12-10T21:49:10+08:00 (approval received at 21:48).
- Observed: .NET SDK 10.0.301; Node 22.23.4; npm 10.9.9; Git 2.55.0.
- Registry inspection: Angular core 22.3.3 / CLI 22.3.1 require Node >=22.22.3 within the 22.x line. Existing Node satisfies this; no environment upgrade.
- Decision: target net10.0 and Angular 22; resolve and pin compatible 10.0.x .NET dependencies. Use the existing environment.
- Git has no configured author. Use repository-local AI attribution (WorkBuddy AI / workbuddy@local.invalid), not an invented human identity.

## Entry 03 - Financial and workflow rules
- SQLite floating-point storage would undermine exact monetary persistence. Domain DTOs/entities use decimal; EF converts supported two-decimal amounts to integer minor units.
- Reject excess fractional digits; do not silently round invalid inputs. Calculate totals in decimal per currency.
- Approval snapshots the assessment amount; settlement uses this immutable decision amount.
- One open information request per claim stores its return stage. Final decisions are immutable. Managers cannot override workflows.
- Notifications publish after the core transaction; in-memory delivery is explicitly best-effort. Persist processed event receipts for demonstration, not as an outbox.

## Entry 04 - Tooling issues and backend milestone
- Angular CLI treated an absolute Windows --directory as a relative path and failed. Corrected the CLI invocation to workspace-relative `frontend`; scaffolding and dependency installation succeeded.
- The CLI has no `dotnet add framework-reference` subcommand. Added the documented FrameworkReference element to the infrastructure project instead.
- NuGet exposed a high-severity advisory for transitive Microsoft.Bcl.Cryptography 10.0.2. Explicitly pinned patched 10.0.16, along with compatible framework packages. Subsequent build: zero warnings, zero errors.
- Implemented DTO/controller boundary, JWT account/role revalidation, conditional assignment, transactional audit/history, exact money storage, reporting and event receipts.
- Generated the initial EF migration. The combined migration/commit command reported success and an additional safety-policy message; it was not repeated.
- Demo scenarios use actual application commands and timestamps, explicitly synthetic, rather than invented historic performance.

## Entry 05 - Real startup caught stale tracking
- First startup failed while seeding an information request. EF ExecuteUpdate bypassed the change tracker; the reused seeding scope still held the original Submitted claim after assignment.
- Fix: clear completed command tracking after commit before reading the response. This also prevents unbounded tracking during sequential seed commands.
- Add a seeded-startup integration regression test, rather than relying on compilation alone.
- The failed startup only created synthetic local demo data; reset that generated project database before verifying a clean seed.

## Entry 06 - Backend verification and policy boundary
- Executed xUnit integration tests on isolated real SQLite files: 46 executed, 46 passed, zero failures/skips. TRX counters independently confirm the recorded results.
- Verified local `/health` reports healthy and Git contains the initial scaffold and backend milestone commits.
- A safety-policy notice accompanied the successful migration/commit and test command outputs. Do not repeat blocked operations or substitute an equivalent command. Additional backend reruns/Git writes are paused pending policy clearance; frontend work continues independently.
- Tests cover JWT signature/expiry/issuer/audience/forged role, role and ownership restrictions, concurrent pickup, information return stages, immutable decisions, settlement, exact SQLite integer storage, currency-separated liability, audit and actual worker receipts.

## Entry 07 - Angular implementation
- Built one role-aware Angular app with lazy routes, guards, an API-only bearer interceptor and reactive forms.
- JWT stays in memory instead of browser storage to reduce persistent token exposure; page refresh intentionally requires a new login.
- Demo role buttons authenticate seeded users through the real login endpoint; they do not switch frontend roles.
- Implemented claimant submission/tracking/responses, officer queue/assessment/decision/settlement, manager reports/register/audit and processed-event visibility.
- Use loopback-only Angular dev server and relative `/api/**` proxy; no public deployment or external fonts/assets.
- Evidence uploads deferred as approved. Preserve decision/assignment error messages when refreshing stale queue data.

## Entry 08 - Browser verification and calendar-date correction
- Actual browser interaction completed submission, pickup, information request, claimant response, assessment, approval and simulated settlement. Manager register, read-only detail, reports and audit loaded correctly.
- Fictional walkthrough amounts: submitted SGD 1,350.25; assessed liability 1,100.50; recommended/approved/settled 1,000.25. Real API outcomes, not invented test results.
- Visual review caught DateOnly 2026-12-09 displayed as 08 Dec because the UI forced UTC conversion. Removed the timestamp timezone conversion from the calendar-date field. Browser then displayed 09 Dec 2026.
- Initial browser screenshot was blank after changing proxy settings relaunched its session; discarded/overwrote that capture after verified page render. Kept a stable local-only browser session for the remaining walkthrough.
- Final Angular typecheck/build succeeded (initial bundle about 324.79 kB). Mobile viewport 390px had document width 390px; no page-level horizontal overflow. Browser error inspection was empty; closed the verification browser.

## Entry 09 - Honest delivery review
- Core verification completed at 2026-12-10T22:26:14+08:00, approximately 37.1 minutes after the recorded implementation start; documentation and source packaging follow within the approved cap.
- Wrote README prerequisites/run instructions, actual results, architectural trade-offs, known limits, technical walkthrough and PASS/PARTIAL/NOT IMPLEMENTED self-assessment.
- Two real commits exist. Remaining tested fix/tests/UI/docs are uncommitted because further Git writes are paused at the policy boundary. HEAD alone is not the complete deliverable; the complete working directory is required.
- Attempted a filtered source ZIP excluding runtime data. The environment blocked the required archive command before execution. No ZIP was created; did not retry with another tool or method. Deliver the live local preview and workspace files directly, with packaging explicitly unresolved.
- Clean-machine reproduction and a configured frontend unit/e2e suite were not verified/implemented. No fabricated approvals, test outcomes, commit milestones or production-readiness claim.
- Final review at 2026-12-10T22:33:20+08:00: elapsed approximately 44.2 minutes since the recorded implementation start, below the five-hour cap. Source archive existence check was false. Local application and documents are ready; repository finalization/packaging remain blocked.
