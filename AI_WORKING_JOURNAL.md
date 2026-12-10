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
