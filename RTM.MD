# Requirements Traceability Matrix

Verified locally on Windows with .NET 10 and a dedicated SQL Server 2017 test database. Only synthetic accounts and events were used. The temporary SQL login was disabled after the run. See `scripts/integration-localdb.ps1` for the HTTP-level verification and `scripts/smoke.ps1` for the sample-mode checks.

| Use case | Implementation | Verification |
| --- | --- | --- |
| UC-001 Browse, search, filter, page and view | EventsController, EventCatalog, event Razor views | SQL-backed search, category and detail passed. Public Azure SQL-backed search, category filtering and second-page navigation also passed. |
| UC-002 Create account, sign in/out and protect access | AccountController, Identity registration, role-protected controllers | Signup, signin, signout and unauthenticated redirection passed; form token checked. |
| UC-003 Reserve a place | RegistrationsController and RegistrationService; event row lock and a unique composite key | Successful, duplicate and full-event responses passed. Two competing requests reserved exactly one final seat in local SQL Server. The hosted app also passed a one-seat reservation and duplicate rejection without a capacity change. |
| UC-004 Own registrations and cancellation | RegistrationsController and RegistrationService; participant key from signed-in identity | My Registrations, cancellation and freed capacity passed locally. On Azure, cancelling the test reservation restored the available seat. |
| UC-005 Organizer-owned event workflows | OrganizerController, owner predicate, validated forms and shared event lock | Create, edit, publish and eligible draft deletion passed. A different Organizer's request for the draft returned 404 locally, without details. On Azure, the owner could see the draft, while anonymous and Participant visitors received 404. Hosted cross-organizer walkthrough and organizer cancellation are not yet verified. |
| UC-006 Organizer roster | OrganizerController.Roster, owner-filtered roster | Participant list, reserve count and remaining seats passed. |
| UC-007 Manage categories and organizers | AdminController, unique normalized name, category foreign key, Identity roles | Grant/remove Organizer and create/rename/delete category passed. |
| UC-008 Cross-owner oversight | AdminController and scoped cancellation action | Administrator saw a different organizer's event and cancelled it; public details showed Cancelled. Admin pagination and hosted admin workflows are not yet verified. |
| CI/CD and schema | CI/CD workflow files, EF migrations and tests project | Seven automated rule cases, smoke checks and SQL migration/integration passed locally. [CI](https://github.com/Yadiel31/CampusEvents/actions/runs/48659820875) and [Deploy CEMS](https://github.com/Yadiel31/CampusEvents/actions/runs/48660925768) passed on main at c86c65f. The initial Azure release used manual OneDeploy (e37d134); the later workflow also deployed successfully. The live app reads from Azure SQL. |

The repository is public and the working Azure URL is in the README. Production checks used only synthetic accounts and events. Videos and Blackboard submission are separate deliverables.
