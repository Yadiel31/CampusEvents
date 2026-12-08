# Campus Events Management System

CEMS is an ASP.NET Core 10 MVC application with Razor Views, EF Core, ASP.NET Core Identity and SQL Server. It uses plain CSS. This is a local development copy; it has not been deployed or submitted.

## Build and verify
From the solution directory with .NET 10 installed:

```sh
dotnet restore CampusEvents.slnx
dotnet build CampusEvents.slnx --no-restore
dotnet test CampusEvents.slnx --no-build
pwsh -File scripts/smoke.ps1
dotnet run --project CampusEvents.csproj
```

With no database connection configured, only the public catalogue uses sample data. Account signup deliberately remains unavailable; the sample mode is not proof of the database-dependent use cases.

## Configure a dedicated SQL database
Use a dedicated, explicitly approved SQL Server database and supply the connection privately as `ConnectionStrings__DefaultConnection`. Never paste a connection string or password into Git, logs, a video, or a chat. Review the generated migration before applying it:

```sh
dotnet tool restore
dotnet ef migrations script --idempotent --output obj/CampusSchema.sql
```

Confirm the selected database and apply the reviewed schema separately with a migration identity, not the runtime account. To create the three roles and default categories, run `dotnet run --project CampusEvents.csproj -- --bootstrap` on the authorized database after applying the schema. For a new demo administrator, provide `CEMS_BOOTSTRAP_ADMIN_EMAIL` and `CEMS_BOOTSTRAP_ADMIN_PASSWORD` to this command privately and unset them afterward. With neither provided, it creates only roles and categories. Do not run bootstrap as part of normal web startup.

## Prepare a demo
Create fictional participant and organizer accounts with distinct email addresses, grant an organizer role through Administration, and create categorized future events with different capacities. Keep the organizer-only demo account separate from the administrator. See `docs/Video-checklist.md` and `RTM.MD` for the recording and verification checklist.

## Release
CI and a manually triggered Azure CD workflow are drafted under `.github/workflows`. For Azure, provision an authorized App Service and SQL database separately, configure an OIDC credential and the four Azure variables on the protected GitHub production environment, and configure the app connection in Azure. Use least-privilege migration and runtime identities. The CD workflow does not migrate production or contain deployment credentials. Add the verified deployment URL here only once a deployment is authorized and working.

Deployment URL: not yet deployed.


## SQL verification evidence
Windows SQL Server verification passed for account creation/signin/signout, draft access, catalogue lookups, registration and cancellation, protected organizer/admin actions and the last-seat race. The reusable integration script defaults to LocalDB; it can also use a pre-provisioned test-only SQL database named CampusEvents_Verify_ followed by 12 hex characters, with a scoped SQL login supplied privately in CEMS_TEST_SQLSERVER. Never use a production connection for this test. See RTM.MD for remaining checks.
