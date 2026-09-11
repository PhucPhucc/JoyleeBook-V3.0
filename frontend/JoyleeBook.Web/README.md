# JoyleeBook.Web — Razor Pages và JavaScript

Frontend net8.0 phục vụ trang kiểm tra kết nối JoyleeBook. [Hướng dẫn toàn hệ thống](../../README.md) · [Gateway](../../gateway/JoyleeBook.Gateway/README.md)

## Luồng hoạt động

1. Program.cs đăng ký Razor Pages, phục vụ tài nguyên wwwroot và /health/live.
2. GET / chạy Pages/Index.cshtml.cs. IndexModel đọc Gateway:PublicUrl, dùng môi trường để quyết định có hiển thị liên kết Swagger.
3. Index.cshtml dựng HTML và data-gateway/data-docs; _Layout.cshtml tải CSS và script của trang.
4. Trình duyệt tải wwwroot/js/api-client.js. Hàm request dùng fetch, timeout mặc định 10 giây, ném lỗi khi HTTP không thành công.
5. Script gửi đồng thời sáu health request tới gateway, cập nhật trạng thái và cung cấp nút Kiểm tra lại. Không tự refresh định kỳ.
6. Chỉ trong Development mới có các liên kết Swagger.

Frontend không có DbContext, không nhận mật khẩu SQL và không gọi database. /health/live chỉ nói tiến trình web đang chạy, không nói sáu API khỏe. Trang chưa có đăng nhập, tủ sách hay trình đọc; các folder Pages/Series, Reading, Account, Library, Admin là chỗ dành cho phát triển sau.

## Chỗ sửa code

- Pages/Index.cshtml, Index.cshtml.cs: HTML và cấu hình trang chủ.
- Pages/Shared/_Layout.cshtml: khung trang; _ViewImports.cshtml và _ViewStart.cshtml: import/layout Razor.
- wwwroot/css/site.css: CSS; wwwroot/js/api-client.js: HTTP helper và logic trang trạng thái.
- wwwroot/images: ảnh; chưa có bundler/package.json hoặc npm install.
- appsettings.json: Gateway:PublicUrl mặc định http://localhost:5081.

## Chỉ code frontend, backend chạy Docker

Các lệnh sau chạy tại **thư mục project frontend**, từ gốc solution đi vào bằng `cd frontend/JoyleeBook.Web`.

Chuẩn bị .env ở gốc solution theo [README tổng](../../README.md#setup). Khởi động gateway và dependencies trong subshell, dừng frontend container để giải phóng 5080:

```bash
(cd ../.. && docker compose up -d --build gateway && docker compose stop frontend)
dotnet restore
dotnet watch run --launch-profile http
```

Mở http://localhost:5080. Profile http đặt Development; Ctrl+C dừng. Khi sửa CSS/JS mà trình duyệt giữ bản cũ, mở DevTools tắt cache hoặc hard reload. Nếu chỉ sửa bố cục, frontend vẫn chạy khi backend chưa chạy, nhưng trạng thái sẽ báo không sẵn sàng.

Trong IDE chạy project với profile http; breakpoint ở PageModel chỉ bắt request dựng trang. Các fetch sau khi trang tải chạy ở trình duyệt; xem tab Network/Console và debug API ở service đích.

## Chạy toàn bộ local hoặc Docker

Với backend local, giữ URL gateway mặc định 5081 và theo [code toàn bộ local](../../README.md#local).

Tại **gốc solution**:

```bash
docker compose up -d --build frontend
# Khi dependencies đã chạy, cập nhật riêng frontend:
docker compose up -d --build --no-deps frontend
docker compose logs --tail=100 frontend
```

Dockerfile cần build context gốc solution; container nghe 8080 và publish 5080. Docker không hot reload source.

## Đổi địa chỉ gateway

Tại **thư mục frontend**:

```bash
Gateway__PublicUrl=http://localhost:5081 dotnet watch run --launch-profile http
```

URL được đưa vào HTML để trình duyệt gọi. Tên gateway:8080 chỉ có nghĩa trong Docker network, không dùng làm Gateway:PublicUrl cho trình duyệt host. Nếu đổi origin frontend (scheme/host/port), cập nhật Frontend:Origin tại gateway. Khi frontend HTTPS, gateway công khai cũng phải HTTPS.

## Build và kiểm tra

Tại **thư mục frontend**:

```bash
dotnet build JoyleeBook.Web.csproj -m:1
curl -i http://localhost:5080/health/live
curl -i http://localhost:5080/
```

curl cần web đang chạy. Chưa có project test riêng cho frontend. Với full Compose Development, tại gốc solution chạy `node tests/smoke.mjs --gateway-only`; script chỉ xác minh HTTP/HTML/tài nguyên cùng API, không thực thi trình duyệt.

Kiểm tra tay: sáu trạng thái Healthy, nút refresh khóa khi đang kiểm tra rồi mở lại, link Swagger đúng service, lỗi API hiển thị rõ khi SQL dừng. Không khẳng định UI hoạt động chỉ vì dotnet build thành công.

## Production

Tại **gốc solution**, build image:

```bash
docker build -f frontend/JoyleeBook.Web/Dockerfile -t joyleebook-frontend:release-001 .
```

Đặt DOTNET_ENVIRONMENT và ASPNETCORE_ENVIRONMENT thành Production; Gateway__PublicUrl thành URL API HTTPS công khai. Gateway phải cho phép đúng origin web. Link Swagger bị ẩn ở Production; không cần connection string SQL cho frontend.

Đặt sau HTTPS reverse proxy như [mẫu production](../../README.md#production). Code hiện chưa cấu hình pipeline HTTPS/forwarded headers hoặc xử lý lỗi production hoàn chỉnh; khi thêm redirect/auth cần cấu hình proxy đáng tin cậy và xác minh scheme/host. Không dùng dotnet watch trên server.

## Lỗi thường gặp

- Trang lên nhưng sáu API lỗi: xem Network, kiểm tra gateway 5081, CORS và readiness.
- Gateway__PublicUrl đổi mà vẫn cũ: khởi động lại local process hoặc recreate container với cấu hình mới.
- Không thấy Swagger: web đang ngoài Development; kiểm tra API/gateway cũng cùng môi trường khi muốn dùng docs.
- Port 5080 bận: dừng frontend container hoặc tiến trình local trước khi chạy bản khác.
