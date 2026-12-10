# Harbor Claims

Fictional local-only claims management assessment using Angular, ASP.NET Core and SQLite. No proprietary branding, real identities or public hosting.

Implementation in progress. Startup, test commands, actual verification results and limitations will be completed after execution. See docs/ARCHITECTURE.md and AI_WORKING_JOURNAL.md for the approved approach.

## Fictional local demo accounts
All three use the public local demo password `Demo!Claims2026`:
- Claimant: `claimant@harbor.example` (Avery Chen)
- Claims officer: `officer@harbor.example` (Jordan Lee)
- Manager: `manager@harbor.example` (Morgan Ellis)

Passwords are salted/hashed in SQLite with the ASP.NET Core Identity password hasher. These documented demo credentials are deliberately public and must never be reused for real accounts. The JWT signing key is random, stored outside Git in development user-secrets.
