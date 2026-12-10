# Harbor Claims architecture

## Scope
Fictional local-only assessment application for claimant, claims officer and manager. One Angular app, one ASP.NET Core process, SQLite. No real policy validation, payments, email/SMS or proprietary assets. Managers are read-only. Secure file evidence is stretch scope.

## Dependencies
API -> Infrastructure -> Application -> Domain. Application defines DTOs and focused service interfaces; Infrastructure implements persistence-aware use cases with EF Core. No generic repository. Thin controllers provide authenticated actor identity. Workflow rules live outside controllers.

## Relational model
User 1:N Claim (claimant); User 1:N Claim (assigned officer).
Claim 1:N Assignment, StatusHistory, InformationRequest, Assessment.
Claim 1:0..1 Decision; Decision references its Assessment.
Claim 1:0..1 Settlement; Claim 1:N ProcessedEvent.
AuditLog references optional Actor and stores append-only action/entity metadata.
Foreign keys, unique emails/references/decisions/settlements and an active-assignment filtered index protect integrity. Claim.Version is a concurrency token.

## Lifecycle
Submitted -> UnderReview (assignment) -> UnderAssessment (assessment) -> Approved -> Settled.
UnderAssessment -> Rejected. UnderReview or UnderAssessment -> InformationRequested -> stored return stage.
One outstanding information request. Assessment required before either decision. Approval amount must be positive and <= estimated liability. No generic status setter. Final decisions cannot change.

## Security
JWT validates signature, issuer, audience and expiry. Identity password hasher stores salted hashes. Signing material is local configuration/environment only. Backend checks ownership and assignment on every command; inaccessible details return 404. Manager reports/audit require Manager. Managers do not get officer command permission. Angular guards are usability only. No token/password logging. Tokens live in browser memory; reload requires login. Logout does not revoke already issued tokens.

## Transactions and concurrency
Each core mutation includes business records, status history and audit in a single database transaction. Assignment is a conditional update of a still-unassigned Submitted claim. SQLite serialises writes; version tokens protect stale updates. Conflicts return 409. No notification is dispatched until commit. Audits have no edit/delete API.

## Money and reporting
Supported currencies: SGD, AUD, USD (two decimals). C# decimal values persist as exact integer minor units, with explicit upper bounds and scale validation. No FX conversion.
Estimated unresolved exposure uses latest assessment liability, falling back to submitted estimate, for Submitted, UnderReview, InformationRequested, UnderAssessment only.
Approved unpaid liability uses snapshotted approved amounts for Approved only. Rejected/Settled excluded; categories disjoint, grouped by currency.
Performance is elapsed submission-to-decision time over decided claims, including waiting time, attributed to deciding officer. Report sample counts; no data -> null average. Outstanding workload excludes final decisions (Approved/Rejected/Settled); approved unpaid work is separately awaiting settlement.

## REST and messaging
REST provides immediate validated results. An IEventPublisher abstraction and Channel-backed BackgroundService process secondary simulated notifications and store ProcessedEvent receipts. This is not real email/SMS. No Kafka infrastructure for this assessment. In-memory events can be lost on restart, queue overflow or worker failures; receipts do not make publication durable. Production: transactional outbox + durable broker, retry/dead-letter handling and idempotent consumers. Core writes must never be rolled back because a notification failed.

## Verification
xUnit/WebApplicationFactory against isolated real SQLite files: 46 recorded passing cases covering authorisation, workflow, assignment concurrency, decimal storage, currency-separated reporting and worker execution. Angular strict typecheck and production build succeeded; a real browser walkthrough completed all three-role interactions and the approval/settlement path. Calendar-only incident dates must not be timezone-shifted; event/audit timestamps are UTC. See VERIFICATION.md for evidence and honest PARTIAL Git/clean-machine-reproduction boundaries.
