# CEMS Requirements Traceability Matrix

Evidence is reproducible from the repository. Live checks below distinguish basic deployment and identity verification from event and registration workflows that still need production evidence.

| Requirement / use case | Implementation | Verification | Status |
|---|---|---|---|
| UC-001 Browse, search, filter, page and Details | `EventsController.Index/Details`, `EventSearchViewModel`, Razor views | Regression tests; deployed HTTPS `/Events` returned HTTP 200 | LIVE SMOKE VERIFIED / FULL SEARCH AND PAGINATION WALKTHROUGH PENDING |
| UC-002 Account, login, logout and protected access | `AccountController`, ASP.NET Identity, application cookie | User confirmed production registration/login and access to `/Admin`; admin role remained after removing the temporary bootstrap setting | LIVE LOGIN AND ADMIN AUTHORIZATION VERIFIED |
| UC-003 Participant registration | `RegistrationsController.Register`, `RegistrationService` | Duplicate database index test and capacity logic | IMPLEMENTED / LIVE EVENT REGISTRATION AND SQL CONCURRENCY EVIDENCE PENDING |
| UC-004 Registration list and cancellation | `RegistrationsController.Mine/Cancel` | Manual/HTTP verification and database row evidence | IMPLEMENTED / LIVE WALKTHROUGH PENDING |
| UC-005 Organizer lifecycle | `EventsController.Create/Edit/Publish/Cancel/Delete/Manage` | Validation and lifecycle tests/manual evidence | IMPLEMENTED / LIVE WALKTHROUGH PENDING |
| UC-006 Organizer participant roster | `EventsController.Registrations` | Owner predicate and role tests/manual evidence | IMPLEMENTED / LIVE WALKTHROUGH PENDING |
| UC-007 Administrator users/categories | `AdminUsersController`, `AdminCategoriesController` | Administrator dashboard access confirmed live; individual management actions not yet exercised | IMPLEMENTED / ADMIN CRUD WALKTHROUGH PENDING |
| UC-008 Administrator oversight/cancellation | `AdminController.Events/CancelEvent` | Admin route access confirmed live; oversight and cancellation actions not yet exercised | IMPLEMENTED / LIVE WALKTHROUGH PENDING |
| AC-010 Automated regression evidence | `tests/Cems.Tests` and GitHub Actions | Release suite: 12 passed, 0 failed, 0 skipped; deployment workflow run 4 succeeded | VERIFIED LOCALLY AND IN CI / SQL CONCURRENCY EVIDENCE PENDING |
| AC-012 Cloud deployment | Azure App Service F1, OIDC, Azure workflow, Neon PostgreSQL | Run [48217952218](https://github.com/DavG2501/campus-events/actions/runs/48217952218) deployed commit `817c7b6`; `/Events` and `/Account/Login` returned HTTP 200; user confirmed `/Admin` works and role persisted after removing bootstrap setting | LIVE DEPLOYMENT AND IDENTITY PERSISTENCE VERIFIED / EVENT AND REGISTRATION PERSISTENCE WALKTHROUGH PENDING |
| AC-012 Release artifact | CI ZIP and SHA-256 | `cems-release.zip` SHA-256 `12B3FAAAEE48238538B0D6A5EB00A6A49A7E74A7A5E3FBF1B0768AC058C4522F` | LOCAL VERIFIED |
| OPS-HTTP-LOG | HttpLogging middleware | Runtime log inspection | IMPLEMENTED / LIVE LOG REVIEW PENDING |
| OPS-RECOVERY | Release ZIP, migration bundle and recovery SOP | Isolated rehearsal or documented blocker | DOCUMENTED / UNEXECUTED |
