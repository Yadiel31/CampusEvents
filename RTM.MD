# Requirements Traceability Matrix

“Implemented” below means the source path exists and compiles. Features requiring SQL Server have not yet been verified against a running SQL Server database.

| Use case | Implementation | Verified evidence |
| --- | --- | --- |
| UC-001 Browse, search, filter, page and view | EventsController, EventCatalog, event Razor views | Local HTTP smoke: list, filters, second page, detail and hidden draft pass in sample mode. SQL mode pending. |
| UC-002 Create account, sign in/out and protect access | AccountController, Identity registration, role-protected controllers | Compile and anonymous HTTP access boundary; persisted signup/sign-in/out pending. |
| UC-003 Reserve a place | RegistrationsController and RegistrationService; event row lock, eligibility and unique composite key | Rule tests for eligibility, duplicates and full events pass. SQL persistence and concurrency pending. |
| UC-004 Own registrations and cancellation | RegistrationsController and RegistrationService; participant key from signed-in identity | Compiles. SQL cancellation and freed capacity pending. |
| UC-005 Organizer-owned event workflows | OrganizerController, owner predicate, validated forms and shared event lock | Rule tests for lifecycle pass. Role, ownership and persisted workflows pending. |
| UC-006 Organizer roster | OrganizerController.Roster, owner-filtered roster | Compiles. SQL and role verification pending. |
| UC-007 Manage categories and organizers | AdminController, unique normalized name, category foreign key, Identity role management | Compiles. Administrator and SQL verification pending. |
| UC-008 Cross-owner administration | AdminController and scoped cancellation action | Compiles. SQL paging and eligible cancellation pending. |
| CI/CD and schema | CI/CD workflow files, EF migration and tests project | Local build/tests and migration script generation verified. GitHub Actions and Azure release not run. |

