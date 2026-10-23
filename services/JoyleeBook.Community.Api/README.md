# Community: báo cáo vi phạm

Community sở hữu `CommentReports` và `ContentReports` trong `CommunityDb`. `ContentReports` dùng chung cho Series/Chapter; `CommentReports` và API cũ được giữ nguyên. Có gửi/xem báo cáo và kết luận báo cáo Series/Chapter (`Resolved`/`Dismissed`); chưa có thao tác ẩn nội dung.

## Cấu hình runtime

Gateway xác thực JWT; Community kiểm tra `X-Gateway-Key` trước khi đọc danh tính `X-User-*` và kiểm tra quyền nghiệp vụ. Gateway, Community và Notification dùng chung một khóa ít nhất 32 UTF-8 byte; khóa trust phải khác JWT signing key.

- Docker: đặt `GATEWAY_TRUST_KEY` trong `.env` hiện có. Compose truyền cùng giá trị vào `GatewayTrust:Key` của Gateway, Community và Notification. Giữ nguyên các cấu hình khác trong `.env`.
- Local: đặt cùng khóa vào `GatewayTrust:Key` trong `appsettings.Local.json` ignored của cả ba project, hoặc biến môi trường `GatewayTrust__Key` của từng process. File `appsettings.Local.example.json` của Community là mẫu phần cấu hình mới; connection string vẫn cấu hình theo README gốc.
- Community không gọi API khác. Khi gửi report, frontend đọc Series/Chapter qua Gateway rồi gửi kèm snapshot (xem bên dưới).
- Runtime thiếu khóa sẽ dừng lúc startup. EF migration bundle dùng design-time factory, không cần khóa runtime.

Swagger dùng Bearer tại `http://localhost:5081/docs/community/swagger/index.html` trong Development. Gateway xóa khóa/danh tính caller tự gửi rồi gắn lại dữ liệu đáng tin cậy.

## API và nghiệp vụ

- `POST /api/reports/series/{seriesId}` và `POST /api/reports/chapters/{chapterId}`: yêu cầu đăng nhập, body `{ "reason", "storyId", "title", "authorId" }`, trả `201 ContentReportResponse`. `storyId` là Series.Id (bằng `seriesId` khi báo cáo Series); `title`/`authorId` là của chính đối tượng.
- `PUT /api/reports/content/{id}/status`: chỉ `Admin/Censor`, body `{ "status": "Resolved" | "Dismissed", "note"?: "…" }`. Chỉ báo cáo `Pending` mới xử lý được; `409` nếu đã có người xử lý, `404` nếu không tồn tại. Lưu `HandledAt`, `HandledByUserId`, `ModeratorNote` (tối đa 500 ký tự).
- `GET /api/reports/content?targetType=Series&status=Pending&page=1&pageSize=20`: chỉ `Admin/Censor`; bỏ `targetType` hoặc `status` để không lọc theo trường đó. `targetType`: `Series`, `Chapter`; trạng thái: `Pending`, `Resolved`, `Dismissed`. Báo cáo mới luôn là `Pending`.
- `GET /api/reports/comments` và `POST /api/comments/{commentId}/reports` là API cũ. Giao diện `/reports` của app Admin có ba tab tương ứng; tất cả frontend request qua `IApiClient` → Gateway.

Lý do trim, 1–500 ký tự; tiêu đề trim, 1–250 ký tự. Người gửi lấy từ claims. Frontend (`ReportService`) kiểm tra trước khi gửi: Series phải công khai, chưa xóa; Chapter phải có PublishedAt khác null và thuộc Series công khai. Community chặn tự báo cáo bằng `authorId` trong body.

Đánh đổi: snapshot là dữ liệu client khai báo, Community không tự xác minh với Series/Chapters. Client sửa request có thể ghi sai tiêu đề/tác giả hoặc báo cáo nội dung chưa công khai; kiểm duyệt viên đối chiếu nội dung thật qua link "Xem nội dung" trước khi kết luận.

Một người chỉ báo cáo một lần cho mỗi cặp `(TargetType, TargetId)`; unique index SQL bảo vệ cả request đồng thời. `400`: validation/tự báo cáo; `401`: thiếu danh tính đáng tin cậy; `403`: không có quyền xem danh sách; `409`: đã báo cáo. Frontend tự trả `404`/`503` khi đọc đối tượng thất bại và khi đó không gọi Community.

Response chứa `Id`, `TargetType`, `TargetId`, `StoryId`, `ReporterUserId`, `Reason`, `Status`, `CreatedAt`, `TargetTitleSnapshot`, `TargetAuthorIdSnapshot`. `StoryId` tham chiếu Series.Id. Snapshot lấy từ request lúc báo cáo và không cập nhật theo nội dung hiện tại; danh sách vẫn đọc được khi service đích ngừng chạy hoặc nội dung bị xóa. Snapshot chỉ giữ tiêu đề/tác giả, không lưu toàn văn bằng chứng. Không có FK/join xuyên database. CreatedAt trả UTC, kể cả sau khi đọc lại SQL.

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
