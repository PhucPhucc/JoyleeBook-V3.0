# Community: báo cáo vi phạm

Community sở hữu `CommentReports` và `ContentReports` trong `CommunityDb`. `ContentReports` dùng chung cho Series/Chapter; `CommentReports` và API cũ được giữ nguyên. Có gửi/xem báo cáo và kết luận báo cáo Series/Chapter (`Resolved`/`Dismissed`); `Resolved` ẩn nội dung qua endpoint nội bộ của Series/Chapters, `Dismissed` không đổi nội dung.

## Cấu hình runtime

Gateway xác thực JWT; Community kiểm tra `X-Gateway-Key` trước khi đọc danh tính `X-User-*` và kiểm tra quyền nghiệp vụ. Gateway, Community và Notification dùng chung một khóa ít nhất 32 UTF-8 byte; khóa trust phải khác JWT signing key.

- Docker: đặt `GATEWAY_TRUST_KEY` trong `.env` hiện có. Compose truyền cùng giá trị vào `GatewayTrust:Key` của Gateway, Community và Notification. Giữ nguyên các cấu hình khác trong `.env`.
- Local: đặt cùng khóa vào `GatewayTrust:Key` trong `appsettings.Local.json` ignored của cả ba project, hoặc biến môi trường `GatewayTrust__Key` của từng process. File `appsettings.Local.example.json` của Community là mẫu phần cấu hình mới; connection string vẫn cấu hình theo README gốc.
- Community gọi trực tiếp `Series:BaseUrl`, `Chapters:BaseUrl` (xác minh đối tượng report, ẩn danh), và `Notifications:BaseUrl` (báo kết quả xử lý, gửi `X-Gateway-Key`); mặc định local `http://localhost:5107/`, `http://localhost:5103/`, `http://localhost:5106/`, Compose đặt URL container. Timeout mỗi call 3 giây.
- Khi ẩn nội dung hoặc dọn report, Community/Chapters/Series gọi các endpoint `internal/**` trực tiếp (không qua Gateway) và gửi `X-Gateway-Key`. Gateway không được có route tới `/internal/**`.
- Runtime thiếu khóa sẽ dừng lúc startup. EF migration bundle dùng design-time factory, không cần khóa runtime.

Swagger dùng Bearer tại `http://localhost:5081/docs/community/swagger/index.html` trong Development. Gateway xóa khóa/danh tính caller tự gửi rồi gắn lại dữ liệu đáng tin cậy.

## API và nghiệp vụ

- `POST /api/reports/series/{seriesId}` và `POST /api/reports/chapters/{chapterId}`: yêu cầu đăng nhập, body `{ "reason": "Lý do báo cáo" }`, trả `201 ContentReportResponse`.
- `PUT /api/reports/content/{id}/status`: chỉ `Admin/Censor`, body `{ "status": "Resolved" | "Dismissed", "note"?: "…" }`. Chỉ báo cáo `Pending` mới xử lý được; `409` nếu đã có người xử lý, `404` nếu không tồn tại. Với `Resolved`, Community gọi endpoint nội bộ để ẩn nội dung trước khi lưu trạng thái; Chapter chuyển `Locked`, Series chuyển `IsPublish = false` và Chapters khóa toàn bộ chapter chưa xóa của series. Nếu ẩn nội dung lỗi, API trả `503` và report vẫn `Pending`. Với `Dismissed`, nội dung không đổi. Sau khi lưu, ghi `HandledAt`, `HandledByUserId`, `ModeratorNote` (tối đa 500 ký tự), rồi gửi thông báo `Moderation` cho người báo cáo qua `POST internal/notifications`. Gửi thông báo là best-effort: Notification lỗi chỉ ghi log, response vẫn 200. Nội dung thông báo không chứa `ModeratorNote`.
- `DELETE /internal/reports/content/chapters/{chapterId}` và `DELETE /internal/reports/content/series/{seriesId}`: endpoint nội bộ, `X-Gateway-Key`, xóa các report `Pending` của chapter hoặc theo `StoryId` của series. Report `Resolved`/`Dismissed` không bị xóa. Chapters/Series gọi trước khi commit xóa nội dung; lỗi dọn report làm hủy thao tác xóa nội dung.
- `GET /api/reports/content?targetType=Series&status=Pending&page=1&pageSize=20`: chỉ `Admin/Censor`; bỏ `targetType` hoặc `status` để không lọc theo trường đó. `targetType`: `Series`, `Chapter`; trạng thái: `Pending`, `Resolved`, `Dismissed`. Báo cáo mới luôn là `Pending`.
- `GET /api/ratings/series?ids=..&ids=..`: public, tối đa 100 id; trả `{ seriesId, averageRating, totalRatings }` cho từng id (0 khi chưa có đánh giá). Series API dùng cho Author Studio.
- `GET /api/reports/comments` và `POST /api/comments/{commentId}/reports` là API cũ. Giao diện `/reports` của app Admin có ba tab tương ứng; tất cả frontend request qua `IApiClient` → Gateway.

Lý do trim, 1–500 ký tự. Người gửi lấy từ claims. `ReportTargetClient` kiểm tra: Series phải công khai, chưa xóa; Chapter phải được API public Chapters trả về với PublishedAt khác null và thuộc Series công khai. Community chặn tự báo cáo bằng tác giả của chính đối tượng.

Một người chỉ báo cáo một lần cho mỗi cặp `(TargetType, TargetId)`; unique index SQL bảo vệ cả request đồng thời. `400`: validation/tự báo cáo; `401`: thiếu danh tính đáng tin cậy; `403`: không có quyền xem danh sách; `404`: đối tượng không công khai/không tồn tại; `409`: đã báo cáo; `503`: chưa xác minh được service đích. Dependency lỗi không tạo bản ghi.

Response chứa `Id`, `TargetType`, `TargetId`, `StoryId`, `ReporterUserId`, `Reason`, `Status`, `CreatedAt`, `TargetTitleSnapshot`, `TargetAuthorIdSnapshot`. `StoryId` tham chiếu Series.Id. Snapshot lấy từ Series/Chapters lúc báo cáo và không cập nhật theo nội dung hiện tại; danh sách vẫn đọc được khi service đích ngừng chạy hoặc nội dung bị xóa. Snapshot chỉ giữ tiêu đề/tác giả, không lưu toàn văn bằng chứng. Không có FK/join xuyên database. CreatedAt trả UTC, kể cả sau khi đọc lại SQL.

Phân trang: page >= 1, pageSize từ 1 đến 50, mặc định 20; từ chối offset vượt int.MaxValue. Sắp xếp CreatedAt giảm dần rồi Id tăng dần.

## Migration và kiểm chứng

`AddContentReports` tạo bảng và ba index trong CommunityDb; coordinator đã chờ job `community-migrations`. Dùng hai luồng startup trong README gốc. Không sửa migrations cũ.

`RepairCommentSeriesReference` giữ ID migration đã áp dụng trong đợt triển khai. Bản hiện tại có Up/Down rỗng; cột SeriesId và index của Comments do migration cũ `AddSeriesIdToComments` tạo.

Kiểm tra build từ solution root:

```sh
dotnet build JoyleeBook.sln --no-restore -m:1
```

Test project đã được gỡ khỏi checkout và solution. Khi kiểm tra runtime, cần xác minh gửi/lọc report, duplicate đồng thời, quyền Admin/Censor, trust key và lỗi service đích với database đã migrate. Chỉ dọn fixture do lần kiểm tra tạo; không xóa database hoặc dữ liệu có sẵn.

Xem kết quả của đợt triển khai tại `docs/Verification.md`; build/test không thay cho QA browser.
