# JoyleeBook.Analytics.Api — ghi nhận tương tác bất đồng bộ

User story: *Admin theo dõi tương tác của người dùng (lượt đọc, lượt click) qua message queue để việc ghi log không làm chậm thời gian phản hồi của nền tảng.*

Service sở hữu `AnalyticsDb` (login `joyleebook_analytics`), cổng local 5111, route gốc `/api/analytics` qua Gateway (cluster `analytics`, có `ForwardGatewayTrust`).

## Luồng

```
Trình duyệt ──click/đọc──> Blazor Public (IInteractionTracker gom lô, gửi nền)
    └─> Gateway POST /api/analytics/events (public, rate limit 120 request/phút mỗi user, 1200 request/phút chung cho khách)
        └─> Analytics API: kiểm tra → publish `interaction.recorded.v1` (publisher confirm + mandatory) → 202
              RabbitMQ: exchange `joyleebook.events` → queue `joyleebook.analytics.interactions`
                 └─> InteractionConsumerWorker (BackgroundService): gom ≤ 100 message/1 giây → ghi InteractionEvents → ack
```

- Request **không** chạm database: 202 nghĩa là broker đã lưu và route message vào queue. Broker không nhận (mất kết nối, timeout 5 giây, không route được) thì trả 503 `Analytics.QueueUnavailable`; frontend bỏ qua lỗi. Cả lô được publish rồi chờ xác nhận chung nên 503 có thể đến sau khi một phần lô đã vào queue: caller muốn retry phải gửi lại cùng `eventId` (tracker Blazor luôn sinh `eventId` cho mỗi sự kiện) để consumer bỏ qua bản trùng.
- Phía Blazor, click trên phần tử có `data-jl-track` (kèm `data-jl-series`, `data-jl-chapter` nếu có) được `wwwroot/js/interactions.js` báo về `InteractionTracking` → `IInteractionTracker`. Trình đọc chương gọi `TrackRead` một lần mỗi lần mở chương ở chế độ tương tác (prerender không tính). Tracker gom tối đa 20 sự kiện hoặc 3 giây, gửi tuần tự bằng `IApiClient.PostInBackgroundAsync` (không snackbar, không ném lỗi), tối đa 200 sự kiện chờ trong bộ nhớ của circuit.
- Consumer chỉ ack sau khi database commit. Ghi lô lỗi mà database không kết nối được: chờ 5 giây rồi nack `requeue: true` cả lô, message nằm lại trong queue tới khi ghi được (không tính lượt thử). Database vẫn kết nối được thì consumer ghi lại từng message để cô lập message hỏng; message ghi lỗi 5 lần (đếm trong bộ nhớ của instance, reset khi khởi động lại) → dead-letter. Message sai hợp đồng/version hoặc vượt ràng buộc cột (ví dụ `target` sai mẫu/dài quá 64 ký tự): nack `requeue: false` → dead-letter `joyleebook.analytics.interactions.dead` (qua exchange `joyleebook.events.dlx`).
- `InteractionEvents.Id` = `EventId` của message: giao lại cùng message không tạo bản ghi trùng (kiểm tra Id trước khi lưu). Không bảo đảm exactly-once giữa nhiều instance ghi đồng thời cùng một message.
- Mất kết nối broker: consumer thử lại sau 5 giây; publisher mở lại channel ở request sau. `/health/live` không phụ thuộc SQL/RabbitMQ; `/health/ready` và `GET /api/analytics/health` trả 503 khi database **hoặc** broker không truy cập được.

## Hợp đồng

`POST /api/analytics/events` — mọi request phải đi qua Gateway (đúng `X-Gateway-Key`, nếu không 401). Khách vãng lai hợp lệ; nếu Gateway chuyển `X-User-*` thì `UserId` được lưu. Body tối đa 50 sự kiện:

```json
{ "events": [ { "eventId": "…", "type": "Click", "target": "series-card", "seriesId": "…", "chapterId": null, "occurredAtUtc": "2026-10-31T08:00:00Z" } ] }
```

- `type`: `Read` | `Click`; `Read` bắt buộc `chapterId`. `target`: `^[a-z0-9][a-z0-9-]{0,63}$` (lượt đọc dùng `chapter`).
- `eventId` tùy chọn (khác Guid rỗng); thiếu thì API tự sinh. Gửi lại cùng `eventId` không tạo bản ghi trùng.
- `occurredAtUtc` tùy chọn; cũ hơn 1 giờ hoặc vượt hiện tại quá 5 phút thì dùng thời điểm API nhận.
- Kết quả: 202 `{ "accepted": n }`, 400 (`errorCode` `Analytics.*`), 503.

Message `interaction.recorded.v1` (JSON, persistent, `MessageId` = `EventId`):

```json
{ "eventId": "…", "type": "interaction.recorded", "version": 1, "occurredAt": "…Z",
  "data": { "kind": "Click", "target": "series-card", "seriesId": "…", "chapterId": null, "userId": null } }
```

`GET /api/analytics/summary?days=7&utcOffsetMinutes=420` — Gateway policy `admin`, API kiểm tra role Admin. `days` 1–90 (gồm hôm nay, tính từ nửa đêm theo `utcOffsetMinutes`, ±840). Chỉ đếm sự kiện có `OccurredAt` trong khoảng ngày đã chọn (không tính thời điểm tương lai), và tổng được cộng từ số liệu theo ngày nên luôn khớp. Trả tổng số, lượt đọc, lượt click, số người dùng đã đăng nhập khác nhau, số tương tác của khách, số liệu theo ngày, top 10 target được click, top 10 Series được đọc và trạng thái queue (`pending`, `consumers`, `deadLettered`; `null` khi broker không truy cập được). Trang Admin `/interactions` hiển thị dữ liệu này và tra tên Series qua `GET /api/series/lookup`.

## Cấu hình

| Khóa | Docker | Local (`appsettings.Local.json`, ignored) |
|---|---|---|
| `ConnectionStrings:Database` | `AnalyticsDb` / `joyleebook_analytics` | `Server=localhost,14333;…` (xem `appsettings.Local.example.json`) |
| `GatewayTrust:Key` | `GATEWAY_TRUST_KEY` | cùng giá trị với Gateway |
| `RabbitMq:Host`/`Port`/`Username`/`VirtualHost` | `rabbitmq`, 5672, `RABBITMQ_USER` | `localhost`, 5672, `joyleebook` (mặc định trong `appsettings.json`) |
| `RabbitMq:Password` | `RABBITMQ_PASSWORD` | đặt trong file local, không commit |
| `RabbitMq:PrefetchCount`, `RabbitMq:BatchWindowMilliseconds` | 100, 1000 | tùy chọn |

Thiếu GatewayTrust key hoặc thông tin RabbitMQ thì API không khởi động. Mật khẩu RabbitMQ chỉ được áp dụng khi volume `rabbitmq-data` được tạo lần đầu; đổi `RABBITMQ_PASSWORD` sau đó cần `docker compose exec rabbitmq rabbitmqctl change_password <user> <mật khẩu mới>` (không xóa volume).

Chạy local: `docker compose up -d --build sqlserver` (chuẩn bị SQL, migrations và RabbitMQ), sau đó `dotnet watch --project services/JoyleeBook.Analytics.Api run --launch-profile http`. RabbitMQ Management UI: http://localhost:15672 (chỉ bind `127.0.0.1`).

## Schema

Migration `InitialInteractionEvents` tạo `InteractionEvents` (`Id`, `Type` int: Read = 0, Click = 1, `Target` nvarchar(64), `SeriesId`, `ChapterId`, `UserId` nullable — ID tham chiếu, không foreign key — `OccurredAtUtc`, `RecordedAtUtc`) và index `(OccurredAtUtc, Type)`, `(Type, SeriesId, OccurredAtUtc)`. `RecordedAtUtc − OccurredAtUtc` là độ trễ qua hàng đợi. Job `analytics-migrations` áp dụng migration; không có seed.

## Giới hạn

- Route ghi nhận là public (khách cũng được ghi), Gateway chỉ giới hạn theo user đăng nhập và một partition chung cho khách (mọi request đều đến từ máy chủ Blazor nên không chia theo IP được; một nguồn khách bất thường vẫn có thể làm khách khác bị 429); caller tự gọi Gateway có thể gửi sự kiện giả. Số liệu dùng để quan sát xu hướng, không dùng cho quyết định cần độ chính xác tuyệt đối.
- Sự kiện chờ trong circuit Blazor bị mất nếu tiến trình frontend dừng đột ngột; 202 chỉ được trả sau khi broker xác nhận nên phần đã gửi không mất khi Analytics/SQL dừng.
- Chưa có chính sách xóa dữ liệu cũ; bảng tăng theo lưu lượng.
