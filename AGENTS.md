# Working Guidelines for JoyleeBook

## Repository and documentation

- The solution root is the directory containing this file and `JoyleeBook.sln`. Run commands from this directory, not from the parent directory containing `PLAN.md`.
- Read `README.md` for setup and runtime instructions, `docs/Architecture.md` for the system design, and `docs/Verification.md` for previously verified behavior. Never treat old verification results as evidence for a new change.
- Communicate with the user in Vietnamese. Keep project names, API paths, field names, and required technical terms unchanged.

## Architecture and scope

- Use .NET 8 as pinned by `global.json`: Blazor Web App (Interactive Server) + JavaScript -> YARP -> APIs -> SQL Server.
- `frontend/JoyleeBook.Web` contains Razor components under `Components` and assets under `wwwroot`. Blazor pages call C# services through `Services/Common/IApiClient`; browser health checks use `wwwroot/js/api-client.js`. All frontend API calls go through the gateway; the frontend never accesses a database directly.
- Keep layout components in `Components/Layout`, reusable UI in `Components/Shared`, and page orchestration in `Components/Pages`. Use the shared MudBlazor theme and semantic `--jl-*` tokens; follow `frontend/JoyleeBook.Web/Design-System.md`. Do not duplicate providers or hardcode colors in pages. Prefer native MudBlazor components for controls, navigation, feedback, and containers; shared wrappers should only add reusable product defaults. Use custom Razor/CSS for product-specific composition and responsive layout that MudBlazor parameters do not cover.
- `gateway/JoyleeBook.Gateway` owns routing and CORS only. It must not contain a `DbContext` or business logic.
- Keep exactly six API services: Authentication, Story, Chapters, Library, Community, and Notification. The Story project is currently `services/JoyleeBook.StoryService.Api`. Applications must not reference one another's projects; communicate across service boundaries through HTTP.
- Each API owns its own `DbContext`, database, SQL login, entities, and migrations. Never join tables, create foreign keys, or directly access another service's database. Use `StoryId` when referencing a story across service boundaries.
- Put controllers in `Controllers`, business logic in `Services`, interfaces in `Services/Interfaces`, HTTP contracts in `DTOs`, entities in `Entities`, and the service's `DbContext` and EF configuration in `Data`.
- Do not expose EF entities as HTTP request or response contracts. Controllers must use DTOs and delegate business rules to services.
- Follow the existing C# style: nullable reference types, implicit usings, project-based namespaces, async I/O, and `CancellationToken` propagation.es`, and the service's `DbContext` and EF configuration in `Data`.
- Do not expose EF entities as HTTP request or response contracts. Controllers must use DTOs and delegate business rules to services.
- Follow the existing C# style: nullable reference types, implicit usings, project-based namespaces, async I/O, and `CancellationToken` propagation.
>>>>>>> origin/view-list-story

## Entity Framework Core and Code First

- Use Code First. Entity classes, `DbContext` configuration, and committed EF Core migrations are the source of truth for the schema owned by each service.
- Keep migrations inside the owning API, normally under `Data/Migrations` or the service's existing `Migrations` directory. Never place migrations for multiple databases in one project.
- Create a migration only after reviewing the entity and model configuration. Use a descriptive migration name and inspect the generated migration and model snapshot before committing.
- Applied migrations are immutable. Do not edit or remove a migration that may already have been applied; create a new corrective migration instead.
- Never use `EnsureCreated` or `EnsureDeleted`. Update schemas with EF Core migrations.
- Apply migrations explicitly with `dotnet ef database update` during local development. In staging and production, apply migrations through a controlled deployment job before the API receives traffic; do not let normal production startup mutate the schema automatically.
- `sql-init` creates databases, logins, users, and development permissions only. Business tables are created and updated by the migrations of the owning service.
- Always confirm the target project, startup project, connection string, database name, and migration diff before applying a migration. Never apply one service's migration to another service's database.
- Do not print connection strings or secrets in commands, logs, migration files, or tracked configuration.

Example commands, run from the solution root:

```sh
dotnet ef migrations add <MigrationName> \
  --project services/JoyleeBook.<Service>.Api \
  --startup-project services/JoyleeBook.<Service>.Api \
  --output-dir Data/Migrations

dotnet ef database update \
  --project services/JoyleeBook.<Service>.Api \
  --startup-project services/JoyleeBook.<Service>.Api
```

Use `services/JoyleeBook.StoryService.Api` for the Story service instead of the generic path shown above.

## Infrastructure contracts

- `/health/live` must not depend on SQL Server. `/health/ready` and the service health API must return HTTP 503 when the database is unavailable, without exposing connection strings or internal exception details.
- YARP preserves API paths and must match both route roots and child paths. Primary prefixes are `auth`, `story`, `chapters`, `library`, `comments`, and `notifications`; inspect gateway configuration for additional route groups.
- Swagger and `/docs/<service>/swagger/...` routes are enabled only in Development. Remove `/docs/<service>` when proxying, keep the relative JSON path `./v1/swagger.json`, and keep the OpenAPI server URL `/`.
- `Gateway:PublicUrl` must be reachable by the browser. `Frontend:Origin` must exactly match the frontend origin. Never expose a Docker-only DNS name as a browser JavaScript URL.

## Manual verification

```sh
dotnet restore JoyleeBook.sln
dotnet tool restore
dotnet build JoyleeBook.sln --no-restore -m:1
docker compose config --quiet
docker compose up -d --build
```

- Select checks appropriate to the change. Report build, migration/database, HTTP/container, and browser verification separately.
- A successful build does not prove that a migration was applied or that an endpoint works against the real database.

## Docker and data safety

- The frontend uses `localhost:5080`, the gateway uses `localhost:5081`, and SQL Server uses `localhost:14333` from the host. Local APIs use ports 5101-5106 in service order. Containers listen on port 8080, and the root Compose file does not publish API ports.
- All eight Dockerfiles use the solution root as their build context. Compose starts SQL Server healthy, then runs `sql-init`, then starts the APIs. `sql-init` exiting with code 0 is expected.
- Docker reads `.env`. Locally running APIs use ignored `appsettings.Local.json` files or environment variables. Never print passwords, commit local configuration, store secrets in tracked appsettings files, bake secrets into images, or overwrite an existing `.env` file.
- Preserve the SQL named volume and keep initialization scripts safe to rerun. Never run `docker compose down -v`, delete databases, or remove data unless the user explicitly requests it.
- `MSSQL_SA_PASSWORD` is only for administration. The six service logins share `SERVICES_DB_PASSWORD` in Development but each login is restricted to its own database. `sql-init` may synchronize existing service login passwords but must not change the `sa` password of an existing volume.
