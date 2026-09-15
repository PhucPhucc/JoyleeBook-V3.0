# Kiến trúc và hướng dẫn triển khai RabbitMQ cho JoyleeBook

## Quyết định

RabbitMQ **không bắt buộc** để JoyleeBook hoạt động đầy đủ. Với phạm vi chức năng đã mô tả, **lý do chính để dùng RabbitMQ là tạo thông báo sau một thao tác khác**: chương mới, truyện đổi trạng thái, bình luận được trả lời hoặc báo cáo được xử lý. Luồng tài khoản mới cũng chỉ có ý nghĩa nếu có thông báo chào mừng. Đồng bộ dữ liệu hiển thị ở Library khi truyện đổi trạng thái là ứng viên khác; các việc nền như thống kê lượt đọc chỉ nên thêm khi dự án có yêu cầu tương ứng.

Nếu số lượng thông báo nhỏ và Notification API xử lý nhanh, gọi HTTP giữa các service vẫn có thể đủ và dễ vận hành hơn. RabbitMQ trở nên đáng dùng khi một thao tác tạo thông báo cho nhiều người, cần lưu công việc để xử lý sau lúc Notification tạm ngừng, hoặc cần thử lại mà không giữ request của người dùng mở quá lâu.

Đề xuất: triển khai trước một luồng `ChapterPublished`, sau đó đánh giá bốn luồng mở rộng ở dưới theo tính năng đã có. Không chuyển toàn bộ giao tiếp giữa sáu API sang RabbitMQ. Frontend vẫn gọi API qua YARP; các thao tác cần kết quả ngay vẫn dùng HTTP.

Tài liệu này là định hướng triển khai, không mô tả tính năng đã có. Bộ khung hiện tại mới có health check, chưa có CRUD, theo dõi truyện, thông báo nghiệp vụ hoặc schema database hoàn chỉnh. Xem [Architecture.md](Architecture.md) và [hướng dẫn phát triển service](../services/Guide.md).

## Database riêng: chọn HTTP hay RabbitMQ?

Sáu API sở hữu sáu database và login riêng. Quy tắc này **không buộc phải có RabbitMQ**; nó buộc các service không đọc, join hoặc tạo foreign key xuyên database. Khi cần dữ liệu của service khác, dùng hợp đồng HTTP để hỏi ngay hoặc hợp đồng event để báo một thay đổi đã xảy ra. Giữ ID như `SeriesId` qua ranh giới service.

| Tình huống | Cách phù hợp | Vì sao |
| --- | --- | --- |
| Chapters cần kiểm tra `SeriesId` trước khi tạo chương | Chapters gọi Series API qua HTTP | Phải có kết quả ngay để chấp nhận hoặc từ chối request. |
| Library cần kiểm tra truyện trước khi lưu theo dõi | Library gọi Series API qua HTTP | Không thể xác nhận sự tồn tại của truyện bằng dữ liệu có thể đến trễ. |
| Chapters đã xuất bản chương; Series cần cập nhật số chương hoặc thời điểm chương mới | `ChapterPublished` qua RabbitMQ, nếu có dữ liệu tổng hợp này | Bản tổng hợp ở SeriesDb được phép cập nhật sau; Series không đọc ChaptersDb. |
| Library đã ghi phiên đọc; Series cần tính bảng xếp hạng truyện | `ReadingSessionCompleted` qua RabbitMQ, nếu có tính năng xếp hạng | Tính toán nền không cần giữ request đọc mở; chỉ ghi nhận một phiên đọc hoàn tất, không phát event cho mỗi lần cuộn trang. |

Hai cách xử lý ở hai dòng cuối là **ví dụ giả định ngoài thông báo**. `ChapterPublished` đã có trong topology đề xuất nhưng chưa có consumer Series; `ReadingSessionCompleted` chưa có hợp đồng hoặc queue trong phần triển khai bên dưới. Nếu thêm, cần định nghĩa producer/consumer, outbox, xử lý trùng và khả năng đồng bộ trễ; chẳng hạn Series dùng `EventId` để không cộng lượt đọc hai lần. Các event khác như chương bị gỡ hoặc tài khoản bị vô hiệu hóa cũng chỉ nên được thiết kế khi có consumer và quy tắc xử lý cụ thể. Việc xóa/vô hiệu hóa liên quan nhiều service còn cần quy trình phối hợp và kiểm tra kết quả, không thể coi một event là bảo đảm mọi database đã cập nhật.

Vì thế, những luồng thông báo được chọn trong tài liệu là **phạm vi đề xuất ban đầu**, không phải giới hạn số luồng của toàn dự án. Không phát event cho mọi lần ghi database chỉ vì các database tách riêng: mỗi event làm tăng hợp đồng phải duy trì, trường hợp gửi lại, dữ liệu đến trễ và kiểm thử cần thực hiện.

## Kiến trúc mục tiêu

[Mở sơ đồ kiến trúc mục tiêu trong Mermaid](<https://mermaid.ai/play?utm_source=ai_live_editor&utm_medium=share#pako:eNp1ksuOmzAUhl_F8qpVc4MwA2FRiRIpnYpEKUQatWQWDjjBGrCpMTPJhKz7HF11077AdDlPkjepA7kQKWFl8_3n8p_jNQxYiKEJ5zF7DiLEBXDcKQXy--RP-NsfGoEwX23__RQPoNn8CO59F70wDsZogTPwAXxBT8gLOEnFQxV2v5MVnyeTMWijlBRg4H-z3DEYIIGf0WqvGhxVBbB8KxcRpoIESBBGgTW-uyDzfA9zIotexrZvRygVmF8TOL5DZhzx1RU-9G2WJDkl4ppi5I-YIPPzNiuZVQ7H6vvvzr30Z-_3ibxS4UlFZeNE7JLYkhwcnJhTMkeyffMnNCzRcBd26PsERyUcSVhvueLHqq29MxMs334FgEbb178UVO3dheAxIiDYvv6mcvY1l4UVBCynwuZYrjQsgLteu2g2I2L4dbOpmS2qTJ5AIs-kNboo1TXTxd7wOJ_FJItqeFhhaUzO0sVpTHAI2kCeGJf3jMVPNXU5paLu1MU_cpyJmsa9WFDmvNilUw-6mFhGnt5LG5yvXb4V2IALTkJoCp7jBkwwT9DuCte71FMo5QmeQlMeOQ7zZTNE_LEZsJjxKZzSjYxPEf3OWHJIwVm-iKA5R3Emb3kayvH3CVpwlBz_ckxDzO3dfqCpaZ0yCTTXcAnNpqEqLUU1dKPXUXvdnq424AqainbT0hVDU3Xttqd0utrtpgFfyrpKS9N1Q-3dqNqN0e1omrH5DxY_VQ8>)

Đường liền từ Gateway là request/response HTTP. Các mũi tên qua RabbitMQ là công việc bất đồng bộ; không đi qua Gateway và không thay thế API đọc dữ liệu. Mỗi service chỉ nối tới database của mình. Các API không tham chiếu project của nhau; hợp đồng event cần được quản lý riêng và triển khai tương thích theo version.

Sáu database vẫn nằm trên SQL Server như kiến trúc hiện tại, với login riêng của từng API. RabbitMQ là hạ tầng truyền message, không sở hữu dữ liệu nghiệp vụ và không truy cập SQL Server thay service.

## Sơ đồ các luồng đề xuất

[Mở sơ đồ các luồng đề xuất trong Mermaid](<https://mermaid.ai/play?utm_source=mermaid_live_editor&utm_medium=share#pako:eNplkE9vgkAQxb_KZk5tohZkReXQxOClCZoWbwUPC4yyKezaZbf_rN-9i9hI2j3NzHu_N9k5Qi4LhAB2lXzPS6Y0ieJUEPvCJCzZQaNqyOLxYUuGw_vvy-TRZBVvSiy-SZzELMu4Xj1tO2yTbFBx7EFdv9FMm8YGiP2Z69yrJJR1bQTXn70tdoRCx3ioOBbkjthKKts3snrrwYtkYXRpnTxnmktxTVjkuTRChwqZ7gFxK5IoiXimmOo2dkp0xtZS890lLMZXg81_ep30XX8jSLRMbi7xy-z2Iq070kp9ttVhAHvFCwi0MjiAGlXN2haOLZmC_V6NKQS2VFiYj2HB1Mswl5VUKaTiZPkDE89S1r8RSpp9CcGOVY3tzKGwF1hytlfsakFRoArbC0EwOSdAcIQPCMbTke84c5c6Y89zXZfOBvAJgTuno7FLqTv1fcebeq5_GsDXeakzmlFnTunYcyYTn85mpx9Exbw4>)

Library chỉ nhận `ChapterPublished` và `SeriesStatusChanged`; Notification nhận các sự kiện Community/Authentication hoặc `NotificationRequested` từ Library. Mỗi loại event dùng routing key và queue của consumer phù hợp, thay vì gửi mọi event tới mọi service.

## Luồng ưu tiên: chương mới và thông báo

1. Chapters ghi chương đã xuất bản và event `chapter.published.v1` vào outbox của **ChaptersDb** trong cùng transaction.
2. Worker của Chapters gửi event; Library nhận, tra người theo dõi `SeriesId` trong **LibraryDb** và ghi các yêu cầu `notification.requested.v1` vào outbox của Library.
3. Worker của Library gửi các yêu cầu; Notification nhận và lưu thông báo trong **NotificationDb**.

Người xuất bản chương không phải chờ từng thông báo được tạo. `ChapterPublished` mang `EventId`, `OccurredAt`, `SeriesId`, `ChapterId`; từng `NotificationRequested` mang thêm `UserId`, loại thông báo và ID nguồn. Không đưa toàn bộ nội dung chương vào message. Nếu Library phải chia danh sách người theo dõi thành nhiều lô, lưu tiến độ và dùng khóa duy nhất cho từng yêu cầu để xử lý lại sau lỗi mà không phát thiếu hoặc phát trùng.

## Luồng mở rộng: truyện đổi trạng thái

Series ghi trạng thái mới và `series.status-changed.v1` vào outbox của **SeriesDb**. Event mang `SeriesId`, trạng thái cũ, trạng thái mới, `EventId` và thời điểm thay đổi. Library có thể dùng event để cập nhật dữ liệu hiển thị riêng của mình hoặc tra người theo dõi và phát `NotificationRequested` nếu sản phẩm muốn báo khi truyện hoàn thành/tạm ngừng. Không cần tạo thông báo cho mọi lần chỉnh sửa: định nghĩa rõ những trạng thái nào phát thông báo và tránh gửi lặp khi trạng thái không đổi.

Dữ liệu hiển thị được phép đồng bộ trễ mới phù hợp với event. Nếu trạng thái mới phải có hiệu lực ngay trong một request ở service khác, service đó cần gọi Series API qua HTTP để kiểm tra trạng thái hiện hành.

## Luồng mở rộng: bình luận được trả lời

Community ghi bình luận trả lời và `comment.replied.v1` vào outbox của **CommunityDb**. Community tự xác định `RecipientUserId` từ bình luận gốc mà mình sở hữu; event gửi Notification mang `EventId`, `CommentId`, `ParentCommentId`, `RecipientUserId` và ID nội dung liên quan. Notification tạo thông báo cho người nhận, trừ khi họ tự trả lời bình luận của mình. Không đưa nội dung bình luận hoặc thông tin cá nhân không cần thiết vào event; nếu giao diện cần nội dung mới nhất, lấy qua API Community khi mở thông báo.

## Luồng mở rộng: báo cáo nội dung được xử lý

Community ghi kết quả xử lý báo cáo và `report.resolved.v1` vào outbox của **CommunityDb**. Community tự lấy `ReporterUserId` từ báo cáo mà mình sở hữu; event mang `EventId`, `ReportId`, `ReporterUserId` và mã kết quả phù hợp để hiển thị. Notification báo kết quả nếu sản phẩm có chức năng này. Không đưa ghi chú điều tra nội bộ vào message hoặc thông báo. Nếu một báo cáo được xem xét lại, hợp đồng event phải phân biệt lần xử lý mới để không bị khóa chống trùng của lần trước bỏ qua.

## Luồng mở rộng: tài khoản được tạo

Authentication ghi tài khoản mới và `account.created.v1` vào outbox của **AuthenticationDb**. Event mang `EventId`, `UserId` và thời điểm tạo; Notification tạo thông báo chào mừng nếu tính năng này tồn tại. Không gửi mật khẩu, token, email hay dữ liệu hồ sơ không cần thiết. Đây là trường hợp tùy chọn và riêng nó không đủ lý do để thêm broker.

Các luồng trên là **ứng viên**, không phải yêu cầu phải triển khai tất cả. `NotificationRequested` là hợp đồng chung cho việc yêu cầu tạo thông báo từ Library; các event trực tiếp từ Community/Authentication cũng có thể được Notification chuyển thành bản ghi thông báo theo hợp đồng riêng. Chọn một cách nhất quán khi triển khai, không tạo hai đường xử lý cho cùng một sự kiện. Mỗi event cần version, khóa định danh nguồn và quy tắc ai được nhận thông báo.

Các tác vụ nền khác như xử lý ảnh bìa, lập chỉ mục tìm kiếm hoặc tổng hợp thống kê chỉ là **khả năng mở rộng nếu dự án bổ sung những tính năng đó**. Chúng không nằm trong phạm vi nghiệp vụ và luồng RabbitMQ đã thiết kế ở đây; không nên thêm queue cho chúng chỉ vì hệ thống đã có broker. `fetch()` bất đồng bộ trong JavaScript cũng là một khái niệm khác: nó giúp trình duyệt chờ HTTP mà không bị đứng, không lưu công việc nền giữa các service.

Nếu việc đồng bộ dữ liệu ảnh hưởng đến tính đúng đắn của request hiện tại, cần cân nhắc HTTP hoặc một quy trình phối hợp rõ ràng thay vì chỉ phát event. Ví dụ, Chapters cần xác nhận `SeriesId` tồn tại trước khi tạo chương thì gọi Series API qua HTTP.

## Điều kiện quyết định

Chỉ thêm RabbitMQ khi có ít nhất một nhu cầu rõ ràng: request bị chậm vì phải xử lý nhiều việc phụ, số người nhận thông báo tăng đáng kể, hoặc service nhận có thể tạm ngừng mà công việc vẫn cần được lưu để xử lý tiếp. Trước khi thêm broker, đo thời gian xử lý và tần suất lỗi của luồng HTTP hiện tại.

Chi phí đi kèm là một container/broker cần vận hành, hợp đồng event, giám sát queue, retry, xử lý message lỗi và kiểm thử nhiều tình huống mất kết nối. RabbitMQ không tự bảo đảm một transaction chung giữa SQL Server và broker, cũng không bảo đảm handler chỉ chạy đúng một lần.

## Hướng dẫn triển khai

### 1. Chuẩn bị nghiệp vụ và hợp đồng event

Hoàn thiện các bảng và API nghiệp vụ cần cho luồng đầu tiên: chương được xuất bản trong ChaptersDb, danh sách người theo dõi trong LibraryDb và thông báo trong NotificationDb. Thống nhất `SeriesId`, `ChapterId`, `UserId` và quyền truy cập API. Việc thêm RabbitMQ trước khi có các dữ liệu này chỉ tạo một broker chưa có việc để xử lý.

Định nghĩa event dưới dạng JSON có `EventId` duy nhất, `Type`, `Version`, `OccurredAt` UTC và `Data`. `Data` chỉ mang field mà consumer cần; không dùng EF entity làm hợp đồng. Khi thay đổi payload không tương thích, tạo version mới và cho consumer hỗ trợ version cũ trong giai đoạn chuyển đổi. `EventId` giữ nguyên khi publisher gửi lại cùng một event.

| Routing key | Publisher | Consumer | Payload chính |
| --- | --- | --- | --- |
| `chapter.published.v1` | Chapters | Library | `SeriesId`, `ChapterId` |
| `series.status-changed.v1` | Series | Library | `SeriesId`, `OldStatus`, `NewStatus` |
| `notification.requested.v1` | Library | Notification | `SourceEventId`, `UserId`, `Kind`, ID nguồn |
| `comment.replied.v1` | Community | Notification | `CommentId`, `ParentCommentId`, `RecipientUserId` |
| `report.resolved.v1` | Community | Notification | `ReportId`, `ReporterUserId`, `ResultCode`, lần xử lý |
| `account.created.v1` | Authentication | Notification | `UserId` |

### 2. Thêm broker vào Docker Compose

Thêm service `rabbitmq` vào [docker-compose.yml](../docker-compose.yml) với image có management plugin, named volume riêng, healthcheck và cổng AMQP `5672`. Chỉ publish cổng ra `127.0.0.1` khi cần phát triển API local; management UI `15672` cũng chỉ dùng trên máy dev. Ví dụ cấu hình cần bổ sung:

```yaml
services:
  rabbitmq:
    image: rabbitmq:4-management # Khi triển khai, pin một bản phát hành/digest đã kiểm thử.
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

Đây là phần **bổ sung** vào Compose hiện có: ghép service `rabbitmq` vào `services` và thêm `rabbitmq-data` vào khối `volumes` đang chứa `sql-data`, không tạo hai khối `volumes` ở root. Biến cấu hình tài khoản và image management được mô tả trong [Docker Official Image cho RabbitMQ](https://hub.docker.com/_/rabbitmq/); UI management dùng cổng `15672` theo [tài liệu RabbitMQ](https://www.rabbitmq.com/docs/management).

Thêm tên biến rỗng vào `.env.example`; điền giá trị thật trong `.env` đang có mà không chép đè file. API container nhận `RabbitMq__Host=rabbitmq`, `RabbitMq__User` và `RabbitMq__Password` qua environment; API local dùng `RabbitMq__Host=localhost` và cùng credential trong cấu hình local bị Git bỏ qua. Không đưa password vào `appsettings.json` được theo dõi. Thêm `depends_on: rabbitmq: condition: service_healthy` cho API có worker nếu cần thứ tự startup, nhưng worker vẫn phải kết nối lại khi broker khởi động lại. Không cần sửa YARP hoặc frontend để gọi broker. Tài khoản mặc định từ biến môi trường chỉ nên coi là cấu hình khởi tạo volume mới; volume đã tồn tại cần quy trình quản lý user/password riêng.

### 3. Tạo topology của broker

Tạo một topic exchange durable `joyleebook.events`. Library sở hữu queue durable `joyleebook.library.events` và binding `chapter.published.v1`, `series.status-changed.v1`. Notification sở hữu queue durable `joyleebook.notification.events` và binding cho bốn routing key còn lại ở bảng trên. Mỗi queue có dead-letter queue riêng; cấu hình dead-letter exchange bằng policy hoặc khai báo topology được quản lý có kiểm soát. Khai báo lại cùng thông số phải an toàn khi ứng dụng khởi động lại; thay đổi loại queue hoặc các tham số cố định cần kế hoạch chuyển đổi, không ghi đè queue đang có dữ liệu.

Publisher chỉ được đánh dấu outbox đã gửi khi broker xác nhận **và message đã được route** tới queue cần thiết. Dùng publisher confirms cùng `mandatory=true` hoặc cơ chế phát hiện message không route được; confirm một mình chỉ nói broker đã nhận publish, không chứng minh có consumer queue phù hợp. Message quan trọng cần persistent và exchange/queue durable. Xem [hướng dẫn publisher confirms](https://www.rabbitmq.com/tutorials/tutorial-seven-dotnet) và [RabbitMQ Reliability Guide](https://www.rabbitmq.com/docs/reliability).

### 4. Tạo outbox theo Database First

Tạo SQL script có version **riêng cho từng database cần phát event**: ChaptersDb, LibraryDb, sau đó SeriesDb, CommunityDb và AuthenticationDb nếu mở rộng. Đề xuất quản lý dưới `infrastructure/sqlserver/versions/<TênDb>/`; script triển khai chỉ chạy trên đúng database, ghi nhận version đã áp dụng và có quy trình chạy lại an toàn. Không dùng EF Migrations hoặc `EnsureCreated`. Trước khi scaffold, xác nhận database, connection string và phạm vi bảng; kiểm tra diff sau `--force`, giữ code tùy chỉnh ở file/partial riêng.

Một bản ghi outbox cần ít nhất `EventId` (unique), routing key/version, JSON payload, thời điểm tạo, trạng thái gửi, số lần thử, thời điểm thử tiếp theo và thời điểm broker xác nhận. Transaction nghiệp vụ ghi entity cùng bản ghi outbox. Một `BackgroundService` trong chính API lấy những bản ghi chưa gửi theo lô, publish và đợi confirm rồi cập nhật trạng thái. Nếu publish thất bại hoặc kết quả không chắc chắn, giữ event để thử lại; publisher không tạo `EventId` mới khi retry. Khi chạy nhiều instance, việc lấy lô cần khóa/claim để tránh nhiều worker cùng gửi một bản ghi (consumer vẫn phải chịu được trường hợp trùng).

Riêng Library, xử lý `ChapterPublished` hoặc `SeriesStatusChanged` bằng transaction trong LibraryDb: xác định người nhận, ghi các `NotificationRequested` vào outbox và ghi tiến độ/khóa xử lý nguồn. Chỉ ack event đầu vào sau khi toàn bộ dữ liệu cần để tiếp tục fan-out đã được commit. Với số người theo dõi lớn, chia lô và lưu trạng thái fan-out bền vững; không ack giữa chừng khi các lô còn lại mới nằm trong bộ nhớ.

### 5. Viết publisher và consumer trong đúng service

Thêm `RabbitMQ.Client` 7.x vào các API thật sự phát/nhận event. Giữ controller trong `Controllers`, nghiệp vụ trong `Services`, interface trong `Services/Interfaces`, hợp đồng JSON trong `DTOs` hoặc thư mục event-contract riêng **của từng API**; worker có thể đặt trong `Services`/`Messaging` của service tương ứng. Không tạo project reference giữa các API. Nếu chia sẻ hợp đồng qua một package riêng, package đó chỉ chứa DTO/version, không chứa DbContext hoặc logic nghiệp vụ.

Với client 7.x, publisher dùng `CreateConnectionAsync`, `CreateChannelAsync` với `CreateChannelOptions` bật `PublisherConfirmationsEnabled` và `PublisherConfirmationTrackingEnabled`, rồi `BasicPublishAsync`. Không dùng đồng thời một publishing channel từ nhiều worker; mỗi worker sở hữu channel hoặc đồng bộ truy cập. Consumer dùng `AsyncEventingBasicConsumer`, `BasicConsumeAsync(autoAck: false)`, prefetch giới hạn qua `BasicQosAsync`, `BasicAckAsync` sau commit, `BasicNackAsync` khi thất bại. Payload `ReadOnlyMemory<byte>` phải được giải mã hoặc sao chép trước khi handler trả về. [RabbitMQ .NET/C# Client API Guide](https://www.rabbitmq.com/client-libraries/dotnet-api-guide), [RabbitMQ.Client 7.x API](https://github.com/rabbitmq/rabbitmq-dotnet-client/blob/main/projects/RabbitMQ.Client/IChannel.cs).

Notification ghi thông báo với khóa duy nhất `(SourceEventId, UserId, Kind)` hoặc khóa tương đương trong NotificationDb. Khi event trùng, đọc thấy bản ghi đã có và ack mà không tạo thông báo mới. Community và Authentication cần gửi ID người nhận/nguồn từ database của mình; Notification không được đọc CommunityDb hoặc AuthenticationDb. Lỗi tạm thời thử lại có backoff; message không hợp lệ hoặc hết số lần thử đi vào dead-letter queue để điều tra. Tránh `nack(requeue: true)` liên tục vì có thể tạo vòng lặp rất nhanh.

Giữ `/health/live` độc lập SQL và RabbitMQ. Nếu worker bắt buộc phải hoạt động để API được coi là sẵn sàng, thêm broker vào `/health/ready` của API đó; lỗi trả về phải chung, không lộ credential hoặc chi tiết nội bộ.

### 6. Kiểm tra, vận hành và triển khai dần

Chạy kiểm tra phù hợp từ gốc solution: `dotnet restore JoyleeBook.sln`, `dotnet build JoyleeBook.sln --no-restore -m:1`, `dotnet test JoyleeBook.sln --no-build --no-restore -m:1`, `docker compose config --quiet`, rồi `docker compose up -d --build` khi cần thử tích hợp. Giữ named volume SQL và RabbitMQ; không dùng `docker compose down -v`. Test hạ tầng qua WebApplicationFactory không nên đòi broker thật cho các endpoint không liên quan; test tích hợp RabbitMQ cần broker/SQL thực hoặc môi trường cô lập phù hợp.

Kiểm tra nghiệp vụ: một chương mới tạo đúng một thông báo cho mỗi người theo dõi; trạng thái truyện không đổi không phát thông báo; người tự trả lời bình luận không nhận thông báo; báo cáo xử lý lại được phân biệt với lần trước; event tạo tài khoản không mang dữ liệu nhạy cảm. Kiểm tra lỗi: broker dừng trước/sau SQL commit, worker chết trước khi đánh dấu outbox đã gửi, consumer chết trước ack, cùng event được giao hai lần, queue không có binding, message sai version và dead-letter, nhiều người theo dõi, chạy lại script SQL, khởi động lại broker với volume giữ nguyên. Theo dõi tuổi bản ghi outbox chưa gửi, số message ready/unacked, dead-letter và thời gian từ event tới thông báo. HTTP qua Gateway và kiểm tra bằng trình duyệt phải báo riêng theo [Verification.md](Verification.md); kết quả cũ và trang frontend Healthy không tự chứng minh event mới đã chạy.

Triển khai theo thứ tự: schema/versioned SQL → broker/topology → `ChapterPublished` và chuỗi Chapters–Library–Notification → kiểm tra ổn định → từng luồng mở rộng có nhu cầu thực → quan sát và rollback bằng cách tắt worker/phát event có kiểm soát. Khi rollback code, vẫn giữ outbox, queue và message chưa xử lý để có thể chạy lại; không xóa dữ liệu broker hoặc SQL. Nếu đổi hợp đồng event, consumer phải hỗ trợ cả version cũ trong queue trước khi producer bắt đầu gửi version mới.
