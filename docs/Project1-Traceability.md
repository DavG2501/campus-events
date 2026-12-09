# Traceability Matrix

| Requirement | Implementation | Evidence | Status |
| --- | --- | --- | --- |
| AC-001 to AC-009 | Controllers, Views, EF Core | Source implementation and regression tests | VERIFIED LOCALLY |
| AC-010 | `tests/Cems.Tests` | 2026-12-08 Release run: 9 passed, 0 failed, 0 skipped; CI TRX artifact | PARTIAL - SQL concurrency evidence pending |
| AC-012 | App Service, OIDC, Azure workflow and Bicep | App Service deployed; HTTPS `/Events` smoke returned 500 pending SQL; live workflow acceptance pending | PENDING |
| AC-012 (Release Artifact) | `dotnet publish` + `Compress-Archive` | SHA-256: 12B3FAAAEE48238538B0D6A5EB00A6A49A7E74A7A5E3FBF1B0768AC058C4522F | LOCAL VERIFIED |