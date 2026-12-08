# Requirements Traceability Matrix

Verified locally on Windows with .NET 10 and a dedicated SQL Server 2017 test database. Only synthetic accounts and events were used. The temporary SQL login was disabled after the run. See `scripts/integration-localdb.ps1` for the HTTP-level verification and `scripts/smoke.ps1` for the sample-mode checks.

| Use case | Implementation | Verification |
| --- | --- | --- |
| UC-001 Browse, search, filter, page and view | EventsController, EventCatalog, event Razor views | SQL-backed search, category and detail passed. Second-page navigation verified in sample mode. |
| UC-002 Create account, sign in/out and protect access | AccountController, Identity registration, role-protected controllers | Signup, signin, signout and unauthenticated redirection passed; form token checked. |
| UC-003 Reserve a place | RegistrationsController and RegistrationService; event row lock and a unique composite key | Successful, duplicate and full-event responses passed. Two competing requests reserved exactly one final seat. |
| UC-004 Own registrations and cancellation | RegistrationsController and RegistrationService; participant key from signed-in identity | My Registrations, cancellation and freed capacity passed. |
| UC-005 Organizer-owned event workflows | OrganizerController, owner predicate, validated forms and shared event lock | Create, edit, publish and eligible draft deletion passed. A different Organizer's request for the draft returned 404, without details. Organizer-role-only walkthrough and organizer cancel demonstration pending. |
| UC-006 Organizer roster | OrganizerController.Roster, owner-filtered roster | Participant list, reserve count and remaining seats passed. |
| UC-007 Manage categories and organizers | AdminController, unique normalized name, category foreign key, Identity roles | Grant/remove Organizer and create/rename/delete category passed. |
| UC-008 Cross-owner oversight | AdminController and scoped cancellation action | Administrator saw a different organizer's event and cancelled it; public details showed Cancelled. Multi-page admin verification pending. |
| CI/CD and schema | CI/CD workflow files, EF migrations and tests project | Seven automated rule cases, smoke checks and SQL migration/integration passed locally. GitHub Actions runs and Azure release are pending. |

Deployment, public repository, videos and Blackboard submission have not been completed.
