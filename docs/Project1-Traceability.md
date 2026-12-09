# Traceability Matrix

| Requirement | Implementation | Evidence | Status |
| --- | --- | --- | --- |
| AC-001 to AC-009 | Controllers, Views, EF Core | Source implementation and regression tests; live `/Events`, login and admin-route checks | IMPLEMENTED; core live smoke verified, remaining use-case walkthroughs pending |
| AC-010 | `tests/Cems.Tests` | Release suite: 12 passed, 0 failed, 0 skipped; deployment workflow run 4 succeeded | VERIFIED LOCALLY AND IN CI; SQL concurrency evidence pending |
| AC-012 | App Service, OIDC, Azure workflow, Neon PostgreSQL and Bicep | [Successful workflow run 48217952218](https://github.com/DavG2501/campus-events/actions/runs/48217952218); `/Events` and `/Account/Login` HTTP 200; user confirmed `/Admin` access and role persistence after removing the bootstrap setting | PARTIAL - deployment and identity persistence verified; event/registration persistence walkthrough pending |
| AC-012 (Release Artifact) | `dotnet publish` + `Compress-Archive` | SHA-256: 12B3FAAAEE48238538B0D6A5EB00A6A49A7E74A7A5E3FBF1B0768AC058C4522F | LOCAL VERIFIED |