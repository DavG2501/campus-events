# CEMS Requirements Traceability Matrix

Evidence is reproducible from the repository. Cloud-only requirements remain **PENDING** until a live Azure deployment URL and run IDs are recorded.

| Requirement / use case | Implementation | Verification | Status |
|---|---|---|---|
| UC-001 Browse, search, filter, page and Details | `EventsController.Index/Details`, `EventSearchViewModel`, Razor views | Public catalog and pagination regression tests/manual deployed smoke | IMPLEMENTED / CLOUD PENDING |
| UC-002 Account, login, logout and protected access | `AccountController`, ASP.NET Identity, application cookie | Authentication attributes/rate-limit tests and manual deployed walkthrough | IMPLEMENTED / CLOUD PENDING |
| UC-003 Participant registration | `RegistrationsController.Register`, `RegistrationService` | Duplicate database index test and capacity logic | IMPLEMENTED / NEEDS SQL CONCURRENT EVIDENCE |
| UC-004 Registration list and cancellation | `RegistrationsController.Mine/Cancel` | Manual/HTTP verification and database row evidence | IMPLEMENTED / CLOUD PENDING |
| UC-005 Organizer lifecycle | `EventsController.Create/Edit/Publish/Cancel/Delete/Manage` | Validation and lifecycle tests/manual evidence | IMPLEMENTED |
| UC-006 Organizer participant roster | `EventsController.Registrations` | Owner predicate and role tests/manual evidence | IMPLEMENTED |
| UC-007 Administrator users/categories | `AdminUsersController`, `AdminCategoriesController` | Role reflection and relational integrity tests/manual evidence | IMPLEMENTED |
| UC-008 Administrator oversight/cancellation | `AdminController.Events/CancelEvent` | Page rendering/predicate implementation; SQL evidence pending | IMPLEMENTED / CLOUD PENDING |
| AC-010 Automated regression evidence | `tests/Cems.Tests` and GitHub Actions | Local Release run: 9 passed, 0 failed, 0 skipped on 2026-12-08; CI uploads TRX | IMPLEMENTED LOCALLY |
| AC-012 Cloud deployment | Azure App Service F1, OIDC, Azure workflow, Bicep, migration bundle | App `campus-events-dg` deployed successfully; HTTPS `/Events` returned 500 pending SQL. Basic SQL attempts were blocked by `RegionDoesNotAllowProvisioning` and subscription region policy; Azure Portal also rejected West US 2 before server creation | PENDING |
| AC-012 Release artifact | CI ZIP and SHA-256 | `cems-release.zip` SHA-256 `12B3FAAAEE48238538B0D6A5EB00A6A49A7E74A7A5E3FBF1B0768AC058C4522F` | LOCAL VERIFIED |
| OPS-HTTP-LOG | HttpLogging middleware | Runtime log inspection | IMPLEMENTED / LIVE PENDING |
| OPS-RECOVERY | Release ZIP, migration bundle and recovery SOP | Isolated rehearsal or documented blocker | DOCUMENTED / UNEXECUTED |
