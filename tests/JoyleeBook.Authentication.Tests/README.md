# JoyleeBook.Authentication.Tests

Project xUnit net8.0 kiểm tra **hạ tầng Authentication API** qua Microsoft.AspNetCore.Mvc.Testing. Tham chiếu duy nhất project [JoyleeBook.Authentication.Api](../../services/JoyleeBook.Authentication.Api/README.md); không triển khai thành container hoặc server riêng.

[Hướng dẫn test toàn bộ](../README.md) · [Gốc solution](../../README.md#testing)

## Cách hoạt động và phạm vi

InfrastructureTests tạo WebApplicationFactory<Program>, chọn môi trường và ghi đè ConnectionStrings:Database thành SQL không truy cập được (127.0.0.1:1, AuthenticationDb, timeout ngắn). HTTP chạy bằng test host trong tiến trình; không cần API local, Docker, .env hoặc database thật. Test runner vẫn cần quyền mở socket local để giao tiếp.

Hiện có ba phương thức, sinh ra bốn test case:

- Database_failure_keeps_liveness_and_hides_details: /health/live vẫn 200; /health/ready và /api/auth/health trả 503; body chỉ chứa tên Authentication/Unhealthy; /api/auth trả 404.
- Development_document_only_exposes_routed_health_endpoint: Swagger HTML 200, OpenAPI server /, chỉ có path /api/auth/health.
- Production_disables_swagger: hai InlineData kiểm tra UI và JSON đều 404 ở Production.

Không chứng minh kết nối SQL thành công, quyền login, route YARP, CORS, JavaScript hoặc bấm Swagger UI. Những phần đó thuộc smoke/database/browser check riêng. Khi bổ sung API nghiệp vụ thật, assertion “chỉ một path” hoặc “route gốc 404” có thể cần cập nhật theo hợp đồng mới, không xóa test để che lỗi.

## Chạy tại thư mục project test

Nếu đang ở gốc solution: `cd tests/JoyleeBook.Authentication.Tests`.

```bash
dotnet restore
dotnet test -m:1
# Chỉ một hành vi:
dotnet test --filter 'FullyQualifiedName~Database_failure_keeps_liveness_and_hides_details' -m:1
# Theo dõi thay đổi khi viết test:
dotnet watch test
```

dotnet test tự build nếu không truyền --no-build. Nếu dùng IDE, mở Test Explorer và chạy test của namespace JoyleeBook.Authentication.Tests; không dùng dotnet run để chạy project test.

## Chạy từ gốc solution hoặc CI

```bash
dotnet test tests/JoyleeBook.Authentication.Tests/JoyleeBook.Authentication.Tests.csproj -m:1
# Kết quả TRX, Release, tự restore/build:
dotnet test tests/JoyleeBook.Authentication.Tests/JoyleeBook.Authentication.Tests.csproj -c Release -m:1 --logger trx --results-directory TestResults/Authentication
```

Chỉ dùng --no-build/--no-restore khi đã build/restore đúng configuration cho source hiện tại. Trong CI lưu artifact TestResults/Authentication, kiểm tra exit code; không cần bí mật production. Production ở test là môi trường giả lập của host để xác minh tắt Swagger, không phải test chạy lên server production.

## Đọc kết quả và mở rộng

Kết quả mong đợi hiện tại: 4 passed, 0 failed. Dòng log database Unhealthy là tình huống cố ý, hãy xem assertion/exit code. Lỗi socket permission denied là giới hạn môi trường runner; lỗi restore cần kiểm tra SDK/NuGet. Không thay connection string test thành database thật để làm “Healthy”, vì sẽ phá kịch bản kiểm thử lỗi.

Khi viết test mới, chọn hợp đồng/hành vi có ý nghĩa, giữ vòng đời factory/client được dispose. Database thật và restart kiểm tra theo [tests/README.md](../README.md); không chạy script thay đổi SQL lên production.
