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

## Specialized Skills (Progressive Disclosure)
Quy trình và lệnh thao tác chi tiết được tách thành On-Demand Skills trong thư mục `.agents/skills/`:
- `ef-migration`: Chi tiết lệnh `dotnet ef` và quy trình migrate database cho từng service.
- `blazor-frontend`: Quy chuẩn MudBlazor, Design System `--jl-*`, phân quyền `[Authorize]`.
- `docker-verification`: Port topology, startup workflows và lệnh manual verification.
- `microservice-scaffold`: Cấu trúc thư mục API service, cấu hình YARP Gateway, Swagger.
