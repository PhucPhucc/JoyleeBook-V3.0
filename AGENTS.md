# Working Guidelines for JoyleeBook

## Core Principles & Repository
- **Solution Root**: Chạy mọi câu lệnh từ thư mục chứa `JoyleeBook.sln`.
- **Communication**: Giao tiếp với người dùng bằng Tiếng Việt. Giữ nguyên tên project, API path, field name và technical terms.
- **Tech Stack**: .NET 8 (`global.json`), Blazor Web App (Interactive Server), YARP Gateway, APIs, SQL Server.

## Architecture & Service Boundaries
- **Microservices**: Authentication (5101), Series (5107 - `services/Joyleebook.SeriesService.Api`), Chapters (5103), Library (5104), Community (5105), Notification (5106), Media (5108), User (5109).
- **Data Isolation**: Mỗi API sở hữu DbContext, database và migration riêng. Tuyệt đối không join bảng chéo, không reference chéo project. Dùng `StoryId` khi tham chiếu giữa các service qua HTTP.
- **Contract & Security**: Không expose EF Entities ra HTTP (luôn dùng DTO). JWT validate tập trung tại Gateway. Gateway chuyển danh tính qua header `X-User-*` và service xác thực qua `X-Gateway-Key`.
- **Frontend**: `Public` (5080) và `Admin` (5082) chỉ reference `Web.Shared`. Blazor Server gọi Gateway qua `IApiClient` (browser không gọi trực tiếp Gateway, frontend không truy cập database trực tiếp).

## Database & Data Safety (Golden Rules)
- **Code First**: Sử dụng EF Core migrations. Tuyệt đối **không** dùng `EnsureCreated` hoặc `EnsureDeleted`.
- **Applied Migrations là bất biến**: Không sửa/xóa migration đã apply, luôn tạo migration mới để điều chỉnh.
- **Bảo mật**: Không bao giờ log, in ra console hoặc commit connection string, password, secret.
- **Volume Safety**: Tuyệt đối **không** chạy `docker compose down -v` nếu người dùng không yêu cầu rõ ràng.

- Use .NET 8 as pinned by `global.json`: Blazor Web App (Interactive Server) + JavaScript -> YARP -> APIs -> SQL Server.
- The frontend is two Blazor apps split by audience, plus a shared library: `frontend/JoyleeBook.Public` (guests, readers, authors and Author Studio) and `frontend/JoyleeBook.Admin` (Admin and Censor: users, genres, violation reports). Each app keeps Razor components under `Components` and assets under `wwwroot`; cross-app links use the `Apps:PublicUrl`/`Apps:AdminUrl` settings. Blazor pages call typed clients in `frontend/JoyleeBook.Web.Shared/Clients` (`XxxClient`), which send requests through `Http/IApiClient`; do not build gateway URLs in pages. Only the Blazor server calls the gateway; the browser never calls the gateway or receives tokens. The frontend never accesses a database directly. See `docs/Frontend-Architecture.md` for the frontend structure and sign-in design.
- Keep layout components in `Components/Layout`, app-specific reusable UI in `Components/Shared`, and page orchestration in `Components/Pages`. `frontend/JoyleeBook.Web.Shared` (Razor Class Library) holds what every frontend app shares: DTO `Models`, `Localization` with the embedded translations in `Resources/Translations/<Area>/<Group>.json`, `Theme`, design-system `Joylee*` components, and shared CSS/JS served from `_content/JoyleeBook.Web.Shared/`. Apps reference only Shared, never each other. Protect pages with `[Authorize]` and the policies in `Web.Shared/Auth/AuthorizationPolicies` through `AuthorizeRouteView`; layouts must not check roles. The Gateway and APIs still enforce real permissions. Use the shared MudBlazor theme and semantic `--jl-*` tokens; follow `frontend/JoyleeBook.Web.Shared/Design-System.md`. Do not duplicate providers or hardcode colors in pages. Prefer native MudBlazor components for controls, navigation, feedback, and containers; shared wrappers should only add reusable product defaults. Use custom Razor/CSS for product-specific composition and responsive layout that MudBlazor parameters do not cover.
- `gateway/JoyleeBook.Gateway` owns routing, CORS, JWT validation and route authorization; it checks token/account status through the Authentication API over HTTP. It must not contain a `DbContext` or business logic. APIs remain responsible for business authorization and ownership.
- Keep end-user JWT validation centralized at Gateway for business services; do not add duplicate JWT validation to each business API. Trusted Gateway-to-service identity propagation and API ownership checks are separate requirements. Authentication API's existing JWT handling is unchanged unless explicitly requested.
- Current API services: Authentication, Series, Chapters, Library, Community, Notification, Media, User (`services/JoyleeBook.UserService.Api`, owns view/edit profile; author sign-up stays in Authentication and reading statistics in Library), Export (`services/JoyleeBook.Export.Api`, no database; builds PDF/EPUB from Series metadata and Chapters content over HTTP), and Analytics (`services/JoyleeBook.Analytics.Api`, owns AnalyticsDb; records reads/clicks asynchronously: the ingest endpoint only publishes `interaction.recorded.v1` to RabbitMQ and a background consumer writes the database). The Series project is `services/Joyleebook.SeriesService.Api/JoyleeBook.SeriesService.Api.csproj`; preserve the exact directory casing. Follow the README new-service checklist when adding a service.
- Applications must not reference one another's projects; communicate across service boundaries through HTTP. Login/register, health and published Series reads may be public; protect authoring and account administration.
- Do not treat caller-supplied X-User-* headers as proof of identity. Community, Notification, Media, User, Series, Export and Analytics verify `X-Gateway-Key` before reading them; Chapters and Library do not verify Gateway ingress yet.
- Each API owns its own `DbContext`, database, SQL login, entities, and migrations. Never join tables, create foreign keys, or directly access another service's database. Use `StoryId` when referencing a story across service boundaries.
- Put controllers in `Controllers`, business logic in `Services`, interfaces in `Services/Interfaces`, HTTP contracts in `DTOs`, entities in `Entities`, and the service's `DbContext` and EF configuration in `Data`.
- Do not expose EF entities as HTTP request or response contracts. Controllers must use DTOs and delegate business rules to services.
- Follow the existing C# style: nullable reference types, implicit usings, project-based namespaces, async I/O, and `CancellationToken` propagation.

## Entity Framework Core and Code First

- Use Code First. Entity classes, `DbContext` configuration, and committed EF Core migrations are the source of truth for the schema owned by each service.
- Keep migrations inside the owning API, normally under `Data/Migrations` or the service's existing `Migrations` directory. Never place migrations for multiple databases in one project.
- Create a migration only after reviewing the entity and model configuration. Use a descriptive migration name and inspect the generated migration and model snapshot before committing.
- Applied migrations are immutable. Do not edit or remove a migration that may already have been applied; create a new corrective migration instead.
- Never use `EnsureCreated` or `EnsureDeleted`. Update schemas with EF Core migrations.
- For the standard local workflow, `docker compose up -d --build sqlserver` builds and applies committed migration bundles. Use explicit `dotnet ef database update` with the owning project when debugging EF separately. Never generate new migrations merely to run a cloned project. In staging and production, apply migrations through a controlled deployment job before the API receives traffic; do not let normal production startup mutate the schema automatically.
- The `sqlserver-db` startup runs the shared initialization script to create databases, logins, users, and development permissions before becoming healthy. The one-shot `sql-init` service reruns that idempotent script on every `docker compose up` after `sqlserver-db` is healthy, and every migration job waits for it, so databases and logins added to `init.sql` reach an existing volume without recreating `sqlserver-db`. Business tables are created and updated by the migrations of the owning service.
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

Use `services/Joyleebook.SeriesService.Api` for Series instead of the generic path shown above, and keep its existing `Migrations` output directory. Configure the target connection/environment before running EF commands; do not assume dotnet reads Docker's .env.

## Infrastructure contracts

- `/health/live` must not depend on SQL Server. `/health/ready` and the service health API must return HTTP 503 when the database is unavailable, without exposing connection strings or internal exception details.
- YARP preserves API paths and must match both route roots and child paths. Current primary prefixes are `auth`, `series`, `chapters`, `library`, `comments`, `notifications`, `profiles`, `export`, and `analytics`; inspect gateway configuration for additional route groups. Legacy Story routes still exist but have no active backend; do not use them for new integrations.
- Swagger and `/docs/<service>/swagger/...` routes are enabled only in Development. Remove `/docs/<service>` when proxying, keep the relative JSON path `./v1/swagger.json`, and keep the OpenAPI server URL `/`.
- `Gateway:BaseUrl` must be reachable from the frontend server (`http://gateway:8080` in Docker). `Frontend:Origin` must exactly match the frontend origin.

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

- The Public frontend uses `localhost:5080`, the Admin frontend uses `localhost:5082`, the gateway uses `localhost:5081`, and SQL Server uses `localhost:14333` from the host. Local API ports are Authentication 5101, Series 5107, Chapters 5103, Library 5104, Community 5105, Notification 5106, Media 5108, User 5109, Export 5110, Analytics 5111. RabbitMQ uses `localhost:5672` (Management UI `localhost:15672`) and is started by both standard workflows. Containers listen on port 8080, and the root Compose file does not publish API ports.
- Every Dockerfile uses the solution root as its build context. `docker compose up` starts the demo stack. `docker compose up -d --build sqlserver` starts only database infrastructure: `sqlserver-db` becomes healthy, `sql-init` reapplies `init.sql`, every migration job runs, and the one-shot `sqlserver` coordinator exits 0. All APIs wait for the coordinator. Demo data is seeded by Authentication, Series, Chapters and Library at API startup only when `ASPNETCORE_ENVIRONMENT=Development`. Existing volume data and seeded edits must be preserved. `sql-init` and the migration jobs exiting with code 0 is expected.
- Document only these two standard startup workflows; develop applications with dotnet/IDE. Plain `up` does not rebuild existing images, and selecting `sqlserver` does not stop other containers already running. Put rebuild/switching commands under maintenance.
- Authentication, Series, Chapters, Library, Community, Notification, User, and Analytics have migrations, each applied by its `<service>-migrations` job; Media and Export have no database. When adding schema/service integration, add the owning migration job (waiting for `sql-init`) to the coordinator dependency graph; see README's new-service checklist.
- Docker reads `.env`. Locally running APIs use ignored `appsettings.Local.json` files or environment variables. Never print passwords, commit local configuration, store secrets in tracked appsettings files, bake secrets into images, or overwrite an existing `.env` file.
- Preserve the SQL named volume and keep initialization scripts safe to rerun. Never run `docker compose down -v`, delete databases, or remove data unless the user explicitly requests it.
- `MSSQL_SA_PASSWORD` is only for administration. The service logins share `SERVICES_DB_PASSWORD` in Development but each login is restricted to its own database. `sql-init` may synchronize existing service login passwords but must not change the `sa` password of an existing volume.

## Specialized Skills (Progressive Disclosure)
Quy trình và lệnh thao tác chi tiết được tách thành On-Demand Skills trong thư mục `.agents/skills/`:
- `ef-migration`: Chi tiết lệnh `dotnet ef` và quy trình migrate database cho từng service.
- `blazor-frontend`: Quy chuẩn MudBlazor, Design System `--jl-*`, phân quyền `[Authorize]`.
- `docker-verification`: Port topology, startup workflows và lệnh manual verification.
- `microservice-scaffold`: Cấu trúc thư mục API service, cấu hình YARP Gateway, Swagger.

