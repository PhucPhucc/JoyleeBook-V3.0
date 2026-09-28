# JoyleeBook.Web — Blazor Web App

Frontend .NET 8 dùng Blazor Interactive Server và MudBlazor. `/series`, `/series/{Id}` và `/studio/series` dùng dữ liệu Series qua Gateway; `/` là trang kiểm tra kết nối. Đăng ký/đăng nhập và màn hình quản trị tài khoản đã có; chưa có đầy đủ luồng đọc chương/tủ sách.

Xem [README tổng](../../README.md), [Design System](Design-System.md) và [kiến trúc](../../docs/Architecture.md).

## Chạy và debug

Demo/test toàn bộ: tại solution root chạy `docker compose up`, mở http://localhost:5080.

Phát triển: chạy `docker compose up -d --build sqlserver`, cấu hình và chạy các API/Gateway bằng dotnet theo [hướng dẫn local](../../README.md#local). Chạy FE trong terminal riêng:

```bash
dotnet watch --project frontend/JoyleeBook.Web run --launch-profile http
```

Hoặc chạy project trong IDE với profile http. Frontend dùng 5080, Gateway 5081. Kiểm tra Author Studio cần Authentication và Series; muốn cả sáu health Healthy thì chạy đủ API. Nếu chỉ sửa bố cục, FE có thể chạy nhưng API sẽ báo không sẵn sàng.

Sửa Razor/CSS/JS rồi kiểm tra lại trình duyệt; nếu cache giữ CSS cũ, hard reload. Build/HTTP không thay cho kiểm thử tương tác browser.

## Luồng và vị trí code

Component → service C# → `Services/Common/IApiClient` → Gateway. Layout ở `Components/Layout`, UI dùng lại ở `Components/Shared`, page orchestration ở `Components/Pages`. `App.razor` là shell, `Routes.razor` chứa router/providers.

Dùng theme MudBlazor chung và semantic tokens theo Design System; không thêm provider trùng hoặc hardcode màu trong page. Không có npm/Vite; assets ở wwwroot. FE không nhận SQL credentials hoặc truy cập database.

Health JavaScript dùng `wwwroot/js/api-client.js` và URL Gateway công khai. Nhóm demo Teacher và route /readingbooks đã được gỡ; không còn API mẫu ngoài Gateway trong nhóm này.

## Hai URL Gateway

- `Gateway:BaseUrl`: HttpClient trên Blazor server; local `http://localhost:5081`, Docker `http://gateway:8080`.
- `Gateway:PublicUrl`: JavaScript trong trình duyệt; local/Docker demo đều `http://localhost:5081`.
- `Frontend:Origin` trên Gateway: origin trình duyệt chính xác, mặc định `http://localhost:5080`.

Nếu đổi cổng/host, đổi cả các giá trị liên quan; thay riêng PublicUrl không đổi địa chỉ C# client khi BaseUrl đã có. Không đưa DNS gateway:8080 vào URL cho trình duyệt host.

## Kiểm tra

```bash
dotnet build frontend/JoyleeBook.Web/JoyleeBook.Web.csproj -m:1
curl -i http://localhost:5080/health/live
curl -i http://localhost:5080/
```

Kiểm tra trình duyệt: health, public Series, đăng nhập, Author Studio và quyền truy cập. `/health/live` của FE không kiểm tra các API. Lưu ý request C# từ Blazor server không xuất hiện như fetch đến Gateway trong browser Network.

Xem [bảo trì](../../README.md#maintenance) để rebuild hoặc chuyển chế độ, [giới hạn môi trường](../../README.md#production) trước khi triển khai.
