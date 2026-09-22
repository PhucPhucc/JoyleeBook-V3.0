# Lộ trình phát triển JoyleeBook

Tài liệu này hướng dẫn phát triển JoyleeBook theo hướng microservice mở rộng dần: chỉ thêm service, hạ tầng và pattern khi user story cần đến chúng.

## Hiện trạng

```text
Browser → Blazor Web App (Interactive Server) + JavaScript → YARP Gateway → Authentication API → AuthenticationDb
```

Hiện tại chỉ có Authentication. Các domain khác sẽ được thêm thành microservice và database riêng khi có user story tương ứng.

## CQRS không phụ thuộc Clean Architecture

Có. CQRS là cách tổ chức use case theo hai luồng:

- **Command** thay đổi dữ liệu, ví dụ `RegisterUserCommand` hoặc `ChangePasswordCommand`.
- **Query** chỉ đọc dữ liệu, ví dụ `GetCurrentUserQuery`.

Clean Architecture là cách tổ chức dependency giữa các layer. Hai khái niệm bổ trợ nhau nhưng hoàn toàn độc lập: dự án có thể dùng CQRS trong cấu trúc ASP.NET Core đơn giản, không cần Domain/Application/Infrastructure tách thành nhiều project.

Với JoyleeBook hiện tại, ưu tiên **CQRS nhẹ theo feature trong chính API**:

```text
Features/
  Register/
    RegisterUserRequest.cs
    RegisterUserCommand.cs
    RegisterUserValidator.cs
    RegisterUserHandler.cs
    RegisterUserResponse.cs
```

Controller gọi command/query handler; handler gọi repository hoặc `DbContext`; DTO không trả trực tiếp entity. Khi project lớn và dependency bắt đầu rối mới cân nhắc Clean Architecture.

## Giai đoạn 0 — Xác nhận baseline

Cài .NET SDK đúng phiên bản được khóa trong `global.json`, sau đó chạy tại root solution:

```sh
dotnet restore JoyleeBook.sln
dotnet build JoyleeBook.sln --no-restore -m:1
docker compose config --quiet
```

Chỉ chuyển sang bước tiếp theo khi các lệnh trên thành công.

## Giai đoạn 1 — Chuẩn hóa codebase

Thêm lần lượt:

1. `.editorconfig`: indentation, naming, using, nullable và formatting thống nhất.
2. `Directory.Build.props`: thuộc tính build dùng chung; chỉ bật warnings-as-errors sau khi xử lý warning hiện hữu.
3. `Directory.Packages.props`: quản lý version NuGet tập trung.
4. Pull request template: ticket, thay đổi, cách kiểm tra, migration, config, rollback.
5. Quy ước commit: `feat(auth):`, `fix(gateway):`, `refactor(auth):`.

Không đặt package nghiệp vụ dùng riêng cho Authentication vào cấu hình dùng chung.

## Giai đoạn 2 — CI trước, CD sau

Tạo GitHub Actions chạy trên pull request và push vào `main`:

```text
checkout
→ setup .NET theo global.json
→ cache NuGet
→ dotnet restore
→ dotnet format --verify-no-changes
→ dotnet build --no-restore
→ docker compose config --quiet
→ docker compose build
```

Sau đó bật branch protection cho `main`, require review, require CI pass, Dependabot, secret scanning và CodeQL cho C#.

Chưa cần CD trước khi team có môi trường staging và quy trình deploy rõ ràng. GitHub có hướng dẫn setup SDK, cache NuGet và build .NET trong Actions: <https://docs.github.com/en/actions/tutorials/build-and-test-code/net>.

## Giai đoạn 3 — Phát triển Authentication theo vertical slice

Khi story được chốt, tạo code theo feature thay vì dựng trước layer/folder không dùng:

```text
Features/
  Register/
  Login/
  GetProfile/
```

Mỗi feature đi theo luồng:

```text
Controller → Command hoặc Query → Validator → Handler → Repository hoặc DbContext → Response DTO
```

MediatR là tùy chọn. Với 2–3 use case đầu, handler tự viết và đăng ký DI thường dễ hiểu hơn; chỉ thêm mediator khi lặp lại dispatch/pipeline behavior.

## Giai đoạn 4 — Validation, lỗi và mapping

1. Dùng FluentValidation cho từng command/request; ưu tiên `ValidateAsync` trong handler hoặc endpoint filter.
2. Dùng global exception handler và `ProblemDetails`; không trả stack trace, connection string hoặc lỗi EF cho client.
3. DTO nhỏ map thủ công. Chỉ thêm AutoMapper/Mapster khi mapping lặp lại đủ nhiều để có lợi.

FluentValidation khuyến nghị manual validation hoặc filter async cho dự án mới thay vì auto-validation MVC cũ: <https://docs.fluentvalidation.net/en/latest/aspnet.html>.

Nếu dùng AutoMapper, kiểm tra license trước khi chốt package: <https://docs.automapper.io/en/latest/License-configuration.html>.

## Giai đoạn 5 — Data layer và Code First

1. Tạo entity và `DbSet` chỉ khi story cần model.
2. Tạo migration trong Authentication:

```sh
dotnet ef migrations add AddUsers --project services/JoyleeBook.Authentication.Api
```

3. Review migration trước khi commit.
4. Development tự apply migration khi API khởi động.
5. Khi có staging/production, chạy migration bằng deployment job; không để application startup tự đổi schema.

`DbContext` đã đóng vai trò Unit of Work. Không tạo generic `IRepository<T>` bọc mọi `DbSet`; chỉ tạo repository mang ý nghĩa nghiệp vụ, như `IUserRepository`, khi query/aggregate phức tạp hoặc cần cô lập persistence. Tham khảo: <https://learn.microsoft.com/en-us/aspnet/core/data/ef-mvc/advanced?view=aspnetcore-10.0>.

## Giai đoạn 6 — Security cho Authentication

Khi có login:

- Hash password bằng `PasswordHasher` của ASP.NET Core.
- JWT access token ngắn hạn.
- Authorization policy/role-based authorization.
- Giữ signing key trong environment hoặc secret store, không commit vào appsettings.
- Chỉ thêm refresh token khi story yêu cầu duy trì phiên.
- Rate limit riêng register/login ở gateway.

JWT bearer guidance: <https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-8.0>.

## Giai đoạn 7 — Khi thêm service thứ hai

Chỉ khi service thứ hai thật sự xuất hiện, thêm:

- Typed `HttpClient`.
- `Microsoft.Extensions.Http.Resilience` với timeout, retry và circuit breaker phù hợp.
- Correlation ID.
- OpenTelemetry cho logs, metrics và distributed traces.
- OpenAPI contract rõ ràng giữa các service.
- Rate limiting và request-size limit ở gateway.

Không dùng `Microsoft.Extensions.Http.Polly` mới vì đã deprecated; dùng resilience packages hiện hành: <https://learn.microsoft.com/en-us/dotnet/core/resilience/>.

OpenTelemetry là nền observability phù hợp khi request đi qua nhiều service: <https://learn.microsoft.com/en-us/dotnet/core/diagnostics/observability-with-otel>.

## Giai đoạn 8 — Chỉ thêm khi có dấu hiệu thực tế

- Redis: endpoint đọc nóng hoặc cache cần chia sẻ.
- RabbitMQ/Kafka và Outbox: có event xuyên service cần giao tin cậy.
- Idempotency: command/event có thể bị gửi lại.
- .NET Aspire: Docker/local/hybrid bắt đầu khó điều phối; Aspire hỗ trợ orchestration, service discovery và quan sát ở development, không thay production runtime.

Aspire overview: <https://learn.microsoft.com/en-us/dotnet/aspire/get-started/aspire-overview>.

## Thứ tự ưu tiên

```text
SDK 8
→ code conventions
→ CI build-only
→ story Authentication đầu tiên
→ CQRS nhẹ + FluentValidation + ProblemDetails
→ EF migration + JWT
→ service thứ hai
→ observability + resilience
→ messaging/cache khi có nhu cầu
```

Không thêm CQRS đầy đủ, generic repository, Redis, message broker, Aspire, AutoMapper và Clean Architecture cùng lúc. Chỉ giữ phần tạo giá trị cho story đang làm.
