# JoyleeBook.Public — Blazor Web App

Frontend .NET 8 dùng Blazor Interactive Server và MudBlazor. `/` (cũng là `/series`), `/series/{Id}` và `/studio/series` dùng dữ liệu Series qua Gateway. Đăng ký/đăng nhập, hồ sơ và Author Studio đã có; chưa có đầy đủ luồng đọc chương/tủ sách. Màn hình quản trị (người dùng, thể loại, báo cáo vi phạm) nằm ở app [JoyleeBook.Admin](../JoyleeBook.Admin/README.md); menu Quản trị/Báo cáo trỏ sang `Apps:AdminUrl`.

Xem [README tổng](../../README.md), [Design System](../JoyleeBook.Web.Shared/Design-System.md) và [kiến trúc](../../docs/Architecture.md).

## Chạy và debug

Demo/test toàn bộ: tại solution root chạy `docker compose up`, mở http://localhost:5080.

Phát triển: chạy `docker compose up -d --build sqlserver`, cấu hình và chạy các API/Gateway bằng dotnet theo [hướng dẫn local](../../README.md#local). Chạy FE trong terminal riêng:

```bash
dotnet watch --project frontend/JoyleeBook.Public run --launch-profile http
```

Hoặc chạy project trong IDE với profile http. Frontend dùng 5080, Gateway 5081. Kiểm tra Author Studio cần Authentication và Series. Nếu chỉ sửa bố cục, FE vẫn chạy nhưng các trang cần API sẽ báo lỗi tải dữ liệu.

Sửa Razor/CSS/JS rồi kiểm tra lại trình duyệt; nếu cache giữ CSS cũ, hard reload. Build/HTTP không thay cho kiểm thử tương tác browser.

## Luồng và vị trí code

Component → client C# (`ISeriesClient`, `IChapterClient`… trong `JoyleeBook.Web.Shared/Clients`) → `IApiClient` → Gateway. `ApiClient` gắn Bearer token của phiên hiện tại; đăng nhập dùng cookie chỉ chứa khóa phiên, token nằm trong bộ nhớ server (`JoyleeBook.Web.Shared/Auth`, xem [kiến trúc frontend](../../docs/Frontend-Architecture.md#4-đăng-nhập-và-phân-quyền)). Restart app thì phải đăng nhập lại. Layout ở `Components/Layout`, UI dùng lại trong app ở `Components/Shared`, page orchestration ở `Components/Pages`, model cho form ở `ViewModels`. `App.razor` là shell, `Routes.razor` chứa router/providers.

DTO (`Models`), đa ngôn ngữ (`Resources/Translations/**/*.json` nhúng trong assembly), theme, component `Joylee*`, `ThemePicker`, `LanguagePicker`, `AccountMenu`, `LoginPanel` và CSS/JS chung nằm ở [`JoyleeBook.Web.Shared`](../JoyleeBook.Web.Shared); app nạp asset qua `_content/JoyleeBook.Web.Shared/...` và đăng ký bằng `AddJoyleeWebShared()`, `AddJoyleeGateway()`, `AddJoyleeAuthentication()`, `MapCultureEndpoint()`, `MapAccountEndpoints()`. Trang cần quyền dùng `[Authorize]` với policy trong `AuthorizationPolicies`.

Dùng theme MudBlazor chung và semantic tokens theo Design System; không thêm provider trùng hoặc hardcode màu trong page. Không có npm/Vite; assets ở wwwroot. FE không nhận SQL credentials hoặc truy cập database.

Trình duyệt không gọi Gateway; mọi request API đi từ Blazor server nên token không xuống trình duyệt. Trang `/` là danh sách truyện. Nhóm demo Teacher và route /readingbooks đã được gỡ; không còn API mẫu ngoài Gateway trong nhóm này.

## Cấu hình

- `Gateway:BaseUrl`: HttpClient trên Blazor server; local `http://localhost:5081`, Docker `http://gateway:8080`.
- `Apps:PublicUrl`, `Apps:AdminUrl`: URL trình duyệt mở được của hai app frontend, mặc định `http://localhost:5080` và `http://localhost:5082`.
- `Frontend:Origin` trên Gateway: origin trình duyệt chính xác, mặc định `http://localhost:5080`.

## Kiểm tra

```bash
dotnet build frontend/JoyleeBook.Public/JoyleeBook.Public.csproj -m:1
curl -i http://localhost:5080/health/live
curl -i http://localhost:5080/
```

Kiểm tra trình duyệt: public Series, đăng nhập, Author Studio và quyền truy cập. `/health/live` của FE không kiểm tra các API. Lưu ý request C# từ Blazor server không xuất hiện như fetch đến Gateway trong browser Network.

Xem [bảo trì](../../README.md#maintenance) để rebuild hoặc chuyển chế độ, [giới hạn môi trường](../../README.md#production) trước khi triển khai.
