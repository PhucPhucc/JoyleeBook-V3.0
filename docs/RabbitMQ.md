# RabbitMQ cho JoyleeBook

> **Đã triển khai:** broker `rabbitmq` trong Compose và luồng ghi nhận tương tác `interaction.recorded.v1` của [Analytics](../services/JoyleeBook.Analytics.Api/README.md) (publisher và consumer cùng nằm trong Analytics; publish không qua outbox vì request không ghi database — chỉ trả 202 sau khi broker xác nhận). Các luồng còn lại trong tài liệu này vẫn là định hướng, chỉ thêm khi có nhu cầu thật.

Service quản lý truyện hiện có tên Series. Các field StoryId và routing key story.* bên dưới là hợp đồng đề xuất, chưa triển khai; tên này không chỉ tới một Story API riêng.

## Quyết định

- RabbitMQ **không bắt buộc**. Dùng khi cần thông báo bất đồng bộ sau một thao tác; số lượng nhỏ thì HTTP đủ và dễ vận hành hơn.
- Triển khai trước duy nhất luồng **`ChapterPublished`**. Không chuyển toàn bộ giao tiếp giữa 6 API sang RabbitMQ; thao tác cần kết quả ngay vẫn dùng HTTP qua Gateway.

## Luồng `ChapterPublished`

1. Chapters ghi chương đã xuất bản + event `chapter.published.v1` vào outbox **ChaptersDb** trong cùng transaction.
2. Worker Chapters gửi event; Library nhận, tra người theo dõi theo `StoryId` trong **LibraryDb**, ghi từng `notification.requested.v1` vào outbox Library.
3. Worker Library gửi; Notification nhận và lưu thông báo trong **NotificationDb**.

Event chỉ mang `EventId`, `OccurredAt`, `StoryId`, `ChapterId` — không đưa nội dung chương vào message.

## Hợp đồng event

- JSON gồm `EventId` (duy nhất, giữ nguyên khi gửi lại), `Type`, `Version`, `OccurredAt` UTC, `Data` chỉ chứa field consumer cần.
- Routing keys:

| Routing key | Publisher | Consumer | Payload chính |
| --- | --- | --- | --- |
| `chapter.published.v1` | Chapters | Library | `StoryId`, `ChapterId` |
| `story.status-changed.v1` | Series | Library | `StoryId`, `OldStatus`, `NewStatus` |
| `notification.requested.v1` | Library | Notification | `SourceEventId`, `UserId`, `Kind`, ID nguồn |
| `comment.replied.v1` | Community | Notification | `CommentId`, `ParentCommentId`, `RecipientUserId` |
| `report.resolved.v1` | Community | Notification | `ReportId`, `ReporterUserId`, `ResultCode`, lần xử lý |
| `account.created.v1` | Authentication | Notification | `UserId` |
| `interaction.recorded.v1` (đã triển khai) | Analytics | Analytics (consumer nền) | `Kind`, `Target`, `SeriesId`, `ChapterId`, `UserId` |

## Các luồng mở rộng (chỉ khi có nhu cầu)

- `story.status-changed.v1`: báo truyện hoàn thành/tạm ngừng; không phát khi trạng thái không đổi.
- `comment.replied.v1`: không thông báo khi người dùng tự trả lời bình luận của chính mình.
- `report.resolved.v1`: không đưa ghi chú điều tra nội bộ vào message.
- `account.created.v1`: chỉ làm thông báo chào mừng; tự nó không đủ lý do để thêm broker.

Mỗi event cần version, khóa nguồn và quy tắc ai được nhận. Không phát event cho mọi lần ghi database.

## Hạ tầng (Docker + Topology)

`docker-compose.yml` đã có service `rabbitmq` (`rabbitmq:4-management`, volume `rabbitmq-data`, healthcheck `check_port_connectivity`, cổng `127.0.0.1:5672` và Management UI `127.0.0.1:15672`); `RABBITMQ_PASSWORD` bắt buộc, `RABBITMQ_USER` mặc định `joyleebook`. Cấu hình gốc của đề xuất:

```yaml
services:
  rabbitmq:
    image: rabbitmq:4-management
    hostname: rabbitmq
    environment:
      RABBITMQ_DEFAULT_USER: ${RABBITMQ_USER:?Set RABBITMQ_USER in .env}
      RABBITMQ_DEFAULT_PASS: ${RABBITMQ_PASSWORD:?Set RABBITMQ_PASSWORD in .env}
    ports:
      - "127.0.0.1:5672:5672"
      - "127.0.0.1:15672:15672"
    volumes:
      - rabbitmq-data:/var/lib/rabbitmq
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "-q", "ping"]
      interval: 10s
      timeout: 5s
      retries: 12

volumes:
  rabbitmq-data:
```

- Thêm biến rỗng vào `.env.example`, không chép đè `.env`. API container nhận `RabbitMq__Host=rabbitmq`; API local dùng `localhost`. Không đưa password vào `appsettings.json`.
- **Topology:** 1 topic exchange durable `joyleebook.events`; đã có queue `joyleebook.analytics.interactions` (bind `interaction.recorded.v1`, dead-letter qua `joyleebook.events.dlx` → `joyleebook.analytics.interactions.dead`). Đề xuất thêm: queue durable `joyleebook.library.events` (bind 2 key đầu bảng trên), `joyleebook.notification.events` (bind 4 key còn lại); mỗi queue có dead-letter riêng.
- Publisher bật `PublisherConfirmationsEnabled` + `mandatory=true`; chỉ đánh dấu outbox đã gửi khi broker xác nhận **và đã route** tới queue.

## Outbox (Code First / EF Core Migrations)

- Bảng Outbox được định nghĩa là Entity và cấu hình trong `DbContext` của từng service phát event, quản lý cập nhật schema qua EF Core Migrations.
- Bảng tối thiểu: `EventId` (unique), routing key/version, JSON payload, trạng thái gửi, số lần thử, thời điểm thử lại, thời điểm broker xác nhận. Ghi cùng transaction nghiệp vụ.
- `BackgroundService` trong API: lấy lô chưa gửi, publish, đợi confirm, cập nhật trạng thái; retry giữ nguyên `EventId`; nhiều instance cần khóa lấy lô.
- Library: xử lý event trong 1 transaction (xác định người nhận + ghi outbox + tiến độ); số người theo dõi lớn thì chia lô; ack sau khi commit đủ dữ liệu fan-out.

## Publisher & Consumer (RabbitMQ.Client 7.x)

- Không tham chiếu project giữa các API; hợp đồng event đặt riêng trong từng service.
- Publisher: `CreateConnectionAsync` + `CreateChannelAsync` với `CreateChannelOptions` bật `PublisherConfirmationsEnabled`/`PublisherConfirmationTrackingEnabled`, rồi `BasicPublishAsync`; mỗi worker sở hữu channel riêng.
- Consumer: `AsyncEventingBasicConsumer`, `BasicConsumeAsync(autoAck: false)`, `BasicQosAsync` giới hạn prefetch, ack sau commit, nack khi thất bại; giải mã/sao chép `ReadOnlyMemory<byte>` trước khi handler trả về.
- Notification ghi với khóa duy nhất `(SourceEventId, UserId, Kind)`; gặp event trùng thì ack, không tạo thông báo mới. Lỗi tạm thời retry backoff; hết lần thử → dead-letter. Tránh `nack(requeue: true)` liên tục.
- `/health/live` độc lập SQL và RabbitMQ; broker chỉ thêm vào `/health/ready` nếu worker bắt buộc phải hoạt động.

## Điều kiện quyết định

Chỉ thêm RabbitMQ khi có nhu cầu rõ ràng: request chậm vì xử lý nhiều việc phụ, số người nhận thông báo tăng đáng kể, hoặc service nhận tạm ngừng mà công việc vẫn phải lưu lại — hãy đo HTTP hiện tại trước. Chi phí kèm theo: vận hành broker, hợp đồng event, giám sát queue/retry/dead-letter; không có transaction chung giữa SQL và broker, không bảo đảm exactly-once.

## Thứ tự triển khai

1. Hoàn thiện nghiệp vụ: bảng chương đã xuất bản (ChaptersDb), danh sách theo dõi (LibraryDb), thông báo (NotificationDb).
2. Tích hợp Outbox Entity & EF Core Migrations ở ChaptersDb, LibraryDb, NotificationDb.
3. Broker + topology.
4. Luồng `ChapterPublished` (Chapters–Library–Notification), chạy ổn định.
5. Từng luồng mở rộng khi có nhu cầu thực. Rollback: tắt worker/phát event có kiểm soát; giữ outbox, queue và message chưa xử lý.

## Kiểm tra tối thiểu

- Nghiệp vụ: chương mới → đúng 1 thông báo/người theo dõi; trạng thái không đổi → không thông báo; tự trả lời → không thông báo; report xử lý lại phân biệt được lần trước.
- Lỗi: broker dừng trước/sau SQL commit; worker/consumer chết trước lúc ack; giao trùng event; message sai version → dead-letter; nhiều người theo dõi; restart broker giữ volume.
- Theo dõi: outbox chưa gửi lâu, message ready/unacked, dead-letter, thời gian event → thông báo.
