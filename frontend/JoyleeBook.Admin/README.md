# JoyleeBook.Admin — Blazor Web App quản trị

App Blazor Interactive Server cho Admin và Censor, tách khỏi [JoyleeBook.Public](../JoyleeBook.Public/README.md) theo đối tượng người dùng. Dùng chung [JoyleeBook.Web.Shared](../JoyleeBook.Web.Shared) (client API, đăng nhập, theme, đa ngôn ngữ, component). Thiết kế tổng thể ở [kiến trúc frontend](../../docs/Frontend-Architecture.md).

| Trang | Quyền |
|---|---|
| `/` | Chuyển tới `/users` (Admin) hoặc `/reports` (Censor) |
| `/users`, `/users/{id}`, `/genres` | `CanManageUsers` (Admin) |
| `/reports` | `CanModerate` (Admin, Censor) |
| `/login`, `/access-denied` | Công khai |

Tài khoản quản trị đăng nhập bằng username/mật khẩu (không có Google, không có đăng ký). Reader/Author đăng nhập vào đây sẽ thấy `/access-denied` và có thể đăng xuất từ menu tài khoản. Phiên đăng nhập độc lập với app Public: cookie `JoyleeBook.Admin.Session`, phiên lưu trong bộ nhớ của app này.

## Chạy

Demo: `docker compose up` tại solution root, mở http://localhost:5082.

Phát triển: chạy Gateway và các API như [README tổng](../../README.md#local), rồi:

```bash
dotnet watch --project frontend/JoyleeBook.Admin run --launch-profile http
```

## Cấu hình

- `Gateway:BaseUrl`: Gateway mà server Blazor gọi; local `http://localhost:5081`, Docker `http://gateway:8080`.
- `Apps:PublicUrl`, `Apps:AdminUrl`: link sang app Public (menu Đọc truyện, hồ sơ, nội dung bị báo cáo); mặc định `http://localhost:5080`, `http://localhost:5082`.

## Kiểm tra

```bash
dotnet build frontend/JoyleeBook.Admin/JoyleeBook.Admin.csproj -m:1
curl -i http://localhost:5082/health/live
curl -i http://localhost:5082/users   # chưa đăng nhập: 302 tới /login?returnUrl=%2Fusers
```

Kiểm tra trình duyệt với tài khoản Admin, Censor và Reader. `/health/live` không kiểm tra các API.
