# Campus Events Management System

CEMS is an ASP.NET Core 10 MVC application with Razor Views, EF Core, ASP.NET Core Identity and SQL Server. It uses plain CSS. [Open the deployed Campus Events application](https://campus-events-cems-ave2enddfqeuh7cu.westus-01.azurewebsites.net/).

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
Create fictional participant and organizer accounts with distinct email addresses, grant an organizer role through Administration, and create categorized future events with different capacities. Keep the organizer-only demo account separate from the administrator. See RTM.MD for verification evidence.

## Release

- **Live Azure app:** [Campus Events](https://campus-events-cems-ave2enddfqeuh7cu.westus-01.azurewebsites.net/).
- **Deployment:** Azure App Service (Linux, .NET 10). Azure SQL uses a database-scoped managed identity for runtime reads and writes; the schema was applied separately. The database pauses at the free allowance instead of billing for overages.
- **Verified on Azure:** Anonymous catalog, categories loaded from SQL, sign-in redirect for protected content, and registration and session handling with a fictional participant.
- **CI/CD:** [CI passed](https://github.com/Yadiel31/CampusEvents/actions/runs/48659820875) and [Deploy CEMS succeeded](https://github.com/Yadiel31/CampusEvents/actions/runs/48660925768) from main at commit c86c65f. The first Azure release was uploaded manually; the subsequent GitHub Actions deployment used scoped OIDC for the App Service. The workflow does not migrate the database or store Azure credentials.

## SQL verification evidence
Windows SQL Server verification passed for account creation/signin/signout, draft access, catalogue lookups, registration and cancellation, protected organizer/admin actions and the last-seat race. The reusable integration script defaults to LocalDB; it can also use a pre-provisioned test-only SQL database named CampusEvents_Verify_ followed by 12 hex characters, with a scoped SQL login supplied privately in CEMS_TEST_SQLSERVER. Never use a production connection for this test. See RTM.MD for remaining checks.
