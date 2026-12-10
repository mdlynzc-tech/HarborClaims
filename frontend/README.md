# Harbor Claims Angular application

Single Angular 22 application with claimant, officer and manager routes. Uses reactive forms, guarded lazy routes, a memory-only JWT service and an API-only bearer interceptor. No real external services or proprietary assets.

Run commands from the repository root:

```bash
npm --prefix frontend ci
npm --prefix frontend start
npm --prefix frontend run typecheck
npm --prefix frontend run build
```

The provided start script binds `127.0.0.1:4200` and proxies `/api/**` to the local ASP.NET API on port 5099. Start the backend first. Do not publish the application.

There is no configured frontend unit/e2e runner. Typecheck and the production build were executed successfully; an actual browser walkthrough covered all three roles and the complete approval/settlement path. Browser reload clears the in-memory session.

Full prerequisites, demo credentials, architecture, tests and actual delivery limitations are in [the root README](../README.md), [verification](../docs/VERIFICATION.md) and [the AI journal](../AI_WORKING_JOURNAL.md).
