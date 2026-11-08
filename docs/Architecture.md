# Kiến trúc JoyleeBook

## 1. Cấu trúc đang chạy

Solution .NET 8 có tám ứng dụng: một Blazor Web App Interactive Server, một YARP Gateway và các API có database: Authentication, Series, Chapters, Library, Community, Notification, User, Analytics (cùng Media và Export không có database). RabbitMQ chỉ dùng cho luồng ghi nhận tương tác của Analytics (mục 8). Tên Series thay cho các tham chiếu Story cũ trong tài liệu; không có Story API hoạt động trong solution hiện tại.

Blazor component → client C# (`JoyleeBook.Web.Shared/Clients`) → `IApiClient` → Gateway → controller → service nghiệp vụ → repository → DbContext → database của API. Trình duyệt không gọi Gateway. FE không có DbContext hoặc SQL credentials.

Nhóm demo Teacher/ReadingBook gọi API ngoài Gateway đã được gỡ. Các tích hợp nghiệp vụ tiếp tục dùng IApiClient qua Gateway.

Các ứng dụng không tham chiếu project của nhau. Giao tiếp xuyên service bằng HTTP; không join bảng, tạo foreign key hoặc truy cập database của service khác. Chỉ lưu ID tham chiếu như `StoryId` khi contract đã thống nhất; đổi tên service không tự đổi field của contract.

## 2. FE và Gateway

FE gồm hai app Blazor tách theo đối tượng: `frontend/JoyleeBook.Public` (khách, Reader, Author, Author Studio) và `frontend/JoyleeBook.Admin` (Admin, Censor); phần dùng chung giữa hai app (DTO, đa ngôn ngữ, theme, component design system, CSS/JS) nằm trong Razor Class Library `frontend/JoyleeBook.Web.Shared`. Layout ở `Components/Layout`, UI dùng lại trong app ở `Components/Shared`, page orchestration ở `Components/Pages`. Dùng MudBlazor và semantic tokens theo [Design System](../frontend/JoyleeBook.Web.Shared/Design-System.md).

`Gateway:BaseUrl` dành cho HttpClient trên Blazor server: Docker `http://gateway:8080`, local `http://localhost:5081`. Trình duyệt không gọi Gateway, token không xuống trình duyệt. Kế hoạch tách frontend thành app Public/Admin ở [Frontend-Architecture](Frontend-Architecture.md).

Gateway quản lý routing, CORS, JWT/policy và kiểm tra token/tài khoản với Authentication qua HTTP; không có DbContext hoặc nghiệp vụ truyện. Gateway xóa X-User-Id/Role/Name từ caller rồi tạo lại từ claims đã xác thực.

- `/api/auth`, `/api/users` → Authentication. `/api/auth/me/**` (thông tin tài khoản, đổi mật khẩu, đăng ký tác giả) dùng policy `authenticated`. `/hubs/account/**` (SignalR) → Authentication với policy `authenticated`.
- `/api/series` → Series.
- `/api/chapters` → Chapters.
- `/api/library` → Library.
- `/api/comments`, `/api/reviews`, `/api/reports` → Community.
- `/api/notifications` → Notification.
- `/api/profiles` → User. `/api/profiles/health` public; còn lại dùng policy `authenticated`.
- `/api/analytics` → Analytics. `GET /api/analytics/health` và `POST /api/analytics/events` public (khách cũng được ghi nhận, Gateway giới hạn route ghi nhận 120 request/phút mỗi user đăng nhập và 1200 request/phút chung cho khách); còn lại (`/summary`) dùng policy `admin`.

Route phải bao phủ gốc/con và giữ nguyên path. Gateway hiện còn routes Story/authors/categories và Swagger Story trỏ cluster không có API; đây là cấu hình dư chưa xóa. Không dùng alias `/api/authors/...` để gọi Series.

Swagger chỉ bật Development: `/docs/<service>/swagger/...` bỏ prefix `/docs/<service>` trước khi proxy; API dùng JSON tương đối `./v1/swagger.json` và OpenAPI server `/`.

## 3. Xác thực và phân quyền hiện tại

Quyết định của team: xác thực JWT tập trung tại Gateway, giảm xử lý và cấu hình lặp ở service nghiệp vụ. Không bổ sung xác thực JWT riêng cho Series hoặc mỗi service. Service vẫn kiểm tra role/ownership và cần nhận danh tính qua đường vào nội bộ đáng tin cậy. Xác minh nguồn Gateway là trách nhiệm khác với xác thực lại JWT người dùng.

Authentication phát JWT, quản lý tài khoản và token bị thu hồi. Gateway kiểm tra signature, issuer, audience, lifetime và claims; gọi `/internal/auth/tokens/{jwtId}` để kiểm tra token/tài khoản. Kiểm tra thất bại thì không xác lập danh tính.

Mỗi lần đăng nhập (sign-in, sign-up, Google, become-author) mở một phiên: access token (`Jwt:AccessTokenMinutes`, mặc định 30 phút) mang claim `sid`, kèm refresh token ngẫu nhiên (`Jwt:RefreshTokenDays`, mặc định 7 ngày). AuthenticationDb chỉ lưu SHA-256 của refresh token. `POST /api/auth/refresh` (public) xoay vòng: thu hồi token cũ, cấp cặp token mới cùng `sid`; dùng lại một refresh token đã xoay vòng sẽ thu hồi cả phiên. Sign-out thu hồi access token hiện tại và phiên theo `sid`; đổi mật khẩu, khóa tài khoản, đổi role hoặc Admin đặt lại mật khẩu thu hồi mọi refresh token của tài khoản.

Frontend dùng cookie authentication của ASP.NET Core với `SessionStore` (`ITicketStore`): cookie HttpOnly, SameSite=Lax (`JoyleeBook.Public.Session`) chỉ chứa khóa phiên; access token, refresh token và claims nằm trong bộ nhớ server, JavaScript và trình duyệt không thấy token. Vì circuit Blazor không ghi được cookie, sau khi gọi API đăng nhập circuit cấp mã dùng một lần (30 giây) rồi render form ẩn `POST /account/complete` kèm antiforgery token; request này tạo phiên và ghi cookie. Refresh, đổi role (become-author) và đăng xuất chỉ cập nhật phiên phía server rồi báo `AuthenticationStateProvider`; mỗi phút circuit kiểm tra lại phiên. `ApiClient` làm mới token khi còn dưới 1 phút (khóa theo phiên để nhiều tab không refresh trùng) và thử lại một lần khi Gateway trả 401. Phiên nằm trong bộ nhớ nên frontend chỉ chạy một instance và restart thì phải đăng nhập lại. Chi tiết ở [Frontend-Architecture](Frontend-Architecture.md#4-đăng-nhập-và-phân-quyền).

Authentication API hiện cũng tự kiểm tra JWT cho endpoint bảo vệ của nó; đây là hành vi source đang có, chưa được thay đổi trong đợt dọn tài liệu/demo này.

Policy `admin` áp dụng cho `/api/users` và POST `/api/notifications`; `moderation` (Admin/Censor) áp dụng cho PUT `/api/chapters/{id}/approve` và `/reject`, Chapters API cũng kiểm tra role này; `series-authoring` cho route author và POST/PUT/DELETE Series. Notification GET/PATCH dùng `authenticated` tại Gateway và service kiểm tra người nhận khớp người gọi, kể cả Admin. Sign-up/sign-in, `POST /api/auth/google`, `POST /api/auth/refresh` và đọc Series đã xuất bản là public; Gateway giới hạn tần suất toàn cục cho sign-up (30/phút) và Google sign-in (60/phút); sign-out được bảo vệ tại Authentication API. Health Notification vẫn public.

Gateway, Community, Notification, Media, User, Series, Export và Analytics dùng chung `GatewayTrust:Key` để kiểm tra trust qua `X-Gateway-Key`. Compose lấy giá trị từ `GATEWAY_TRUST_KEY`; khóa này khác JWT signing key, không cần cho migration jobs. Gateway xóa khóa do caller gửi và chỉ gắn khóa thật cho các cluster Community/Notification/Media/User/Series/Export/Analytics. Analytics từ chối mọi request thiếu khóa, kể cả request ẩn danh. Các API này kiểm tra khóa trước khi đọc X-User-Id/Role, không xác thực JWT người dùng lần nữa. Các service còn lại chưa được bổ sung kiểm tra trust trong đợt này.

Community tiếp tục kiểm tra role/ownership. Route gửi content report yêu cầu đăng nhập; danh sách report yêu cầu Admin/Censor ở cả Gateway và Community. Swagger Community dùng Bearer qua Gateway. Khóa chung giúp đơn giản cấu hình; các bên giữ khóa thuộc cùng ranh giới tin cậy, khi thay khóa phải đồng bộ cả ba runtime.

Series kiểm tra Author/Admin và ownership. API hiện dùng `GatewayHeaderAuthenticationHandler`, chỉ tin header mà không xác minh nguồn Gateway. Caller truy cập trực tiếp Series có thể giả mạo danh tính; không publish port API ở Compose giúp hạn chế truy cập từ host nhưng không chứng minh request trong mạng nội bộ đáng tin cậy. Cần sửa ranh giới này trước khi coi xác thực đầu cuối là hoàn chỉnh.

Author Studio gọi `GET /api/series/author/{authorId}` và `GET /api/series/{id}/author/{authorId}`. Frontend không phải nơi quyết định quyền; backend phải thực thi quyền trên mọi thao tác.

## 4. Database, schema và startup

Một SQL Server engine chứa tám database, với tám login riêng:

- AuthenticationDb: UserAccounts (kèm Email/GoogleSubject của tài khoản; Email là nguồn duy nhất cho đăng nhập bằng email/khôi phục mật khẩu, unique khi khác NULL từ migration `AddUniqueUserAccountEmail` và bằng chứng đồng ý điều khoản tác giả `AuthorTermsVersion`, `AuthorTermsAcceptedAtUtc`; các cột hồ sơ DisplayName, Bio, AvatarUrl đã bị drop bởi migration `RemoveProfileFieldsFromUserAccounts` vì hồ sơ thuộc UserDb), RevokedAccessTokens, RefreshTokens (hash refresh token theo phiên `SessionId`, migration `AddRefreshTokens`), EmailVerificationTokens (yêu cầu đổi email chờ xác minh, migration `AddEmailVerificationTokens`) và lịch sử migrations. Bảng AuthorApplications của luồng duyệt đơn cũ đã bị drop bởi migration `ReplaceAuthorApplicationsWithTermsAcceptance`.
- SeriesDb: Series và lịch sử migrations.
- ChaptersDb: Chapters và lịch sử migrations.
- NotificationDb: Notifications (kèm `Url` nullable cho điều hướng từ frontend) và lịch sử migrations; `UserId` là ID tham chiếu, không có foreign key sang AuthenticationDb. API có danh sách phân trang, gửi và đánh dấu đã xem; Development seed thông báo mẫu cho tài khoản demo; chưa kiểm tra người nhận tồn tại qua Authentication.
- CommunityDb: Ratings, Comments, CommentReports, ContentReports và lịch sử migrations.
- LibraryDb: chưa có schema nghiệp vụ.
- AnalyticsDb: InteractionEvents (lượt đọc/lượt click do consumer RabbitMQ ghi; `Id` = `EventId` của message, SeriesId/ChapterId/UserId là ID tham chiếu, không foreign key) và lịch sử migrations.
- UserDb: UserProfiles (khóa `UserId` = Id tài khoản Authentication, không foreign key) và lịch sử migrations. Bản ghi chỉ được tạo ở lần lưu hồ sơ đầu tiên; GET khi chưa có bản ghi trả các trường trống mà không ghi database. Username/role lấy từ danh tính Gateway chuyển xuống, email và ngày tạo tài khoản lấy từ Authentication qua HTTP; UserDb không lưu các giá trị này (cột Email cũ bị drop bởi migration `RemoveEmailFromUserProfiles`). Dữ liệu hồ sơ cũ trong UserAccounts không được chuyển sang (dữ liệu Development là seed).

Dùng EF Core Code First: entity/configuration và migrations đã commit là nguồn sự thật; không EnsureCreated/EnsureDeleted. Script SQL dùng chung chỉ tạo database/login/user/quyền Development, không tạo bảng nghiệp vụ. Migrations nằm trong API sở hữu.

Hai luồng chuẩn:

- `docker compose up`: toàn bộ hệ thống cho demo/test.
- `docker compose up -d --build sqlserver`: SQL và migration jobs; sau đó team chạy dotnet/IDE riêng (API Development tự seed dữ liệu mẫu khi khởi động).

Chuỗi startup: sqlserver-db healthy → `sql-init` chạy lại `init.sql` (idempotent) → tám job migration (Authentication, Series, Chapters, Notification, Community, Library, User, Analytics) chạy độc lập sau `sql-init`. Coordinator sqlserver chờ cả tám job migration thành công và `rabbitmq` healthy rồi thoát 0 → API (Authentication, Series, Chapters, Library, Community, Notification tự seed dữ liệu mẫu ở Development, xem [Seed data](Seed-Data.md)) → Gateway → FE. API chờ schema; Gateway/FE chỉ chờ dependency started, không chờ HTTP readiness. Vì `sql-init` chạy ở mọi lần `up`, database/login mới trong `init.sql` được tạo trên volume đang có mà không cần recreate sqlserver-db.

Full stack có các container chạy lâu dài (SQL, các API, Gateway, FE) và các job chạy một lần (`sql-init`, bảy migration jobs và coordinator). Database-only chỉ giữ sqlserver-db chạy lâu dài nếu trước đó không có ứng dụng Docker đang chạy. Named volumes giữ SQL và Data Protection keys của FE; không xóa volume để cập nhật schema.

Cổng local: FE Public 5080, FE Admin 5082, Gateway 5081, SQL 14333; Authentication 5101, Series 5107, Chapters 5103, Library 5104, Community 5105, Notification 5106, Media 5108, User 5109, Export 5110. Container ứng dụng nghe 8080; Compose không publish port API.

`/health/live` độc lập SQL; readiness và health API trả 503 khi database không truy cập được, không lộ chi tiết lỗi. Kiểm tra kết nối thành công không xác nhận đủ bảng.

## 5. Hiện trạng và định hướng

Authentication đã có đăng ký/đăng nhập/đăng xuất, quản trị tài khoản, thông tin tài khoản của chính người gọi `GET /api/auth/me/account` (`email`, `createdAtUtc`, `authorTermsVersion`, `authorTermsAcceptedAtUtc`, `pendingEmail`), đổi email có xác minh `PUT /api/auth/me/email` + `POST /api/auth/verify-email` (xem bên dưới), đổi mật khẩu `PUT /api/auth/me/password` và đăng ký tác giả tự động `POST /api/auth/me/become-author`: Reader gửi `acceptTerms=true` cùng đúng phiên bản điều khoản hiện hành, API đổi Role sang Author, lưu phiên bản/thời điểm đồng ý, thu hồi token và phiên cũ rồi trả cặp token mới mang role Author (không cần Admin/Censor duyệt). User API sở hữu xem/sửa hồ sơ cá nhân (`GET/PUT /api/profiles/me`) và gọi Authentication để gộp thông tin tài khoản (email, ngày tạo, điều khoản tác giả) và đổi email (`PUT /api/auth/me/email`); trang `/profile` gọi User và Library. Xem [mục 7](#7-gọi-giữa-các-service). Khi Role đổi bằng cách khác, Gateway từ chối token cũ và refresh token bị thu hồi nên người dùng phải đăng nhập lại; đổi mật khẩu thu hồi access token hiện tại và mọi refresh token, nên các phiên khác hết hiệu lực khi access token của chúng hết hạn. Library có thống kê đọc `GET /api/library/stats?days=&utcOffsetMinutes=` tính từ tiến độ và chương đã hoàn thành, và tủ sách (bookmark theo `SeriesId`): `GET /api/library/bookmarks` (kèm tiêu đề/bìa lấy từ Series và tiến độ đọc), `GET /api/library/bookmarks/{seriesId}/status`, `POST /api/library/bookmarks` (chỉ nhận series đã xuất bản) và `DELETE /api/library/bookmarks/{seriesId}`; trang `/bookmarks` của Public gọi các route này. Google sign-in (`POST /api/auth/google`) xác thực ID token với `GoogleAuthentication:ClientId`, liên kết tài khoản theo `GoogleSubject` (không theo email) và tự tạo tài khoản Reader cho Google subject mới; lỗi tải khóa của Google trả 503. Admin tra cứu tài khoản qua OData `GET /api/users/odata/Users` ($filter/$orderby/$top≤100/$skip/$count) và số liệu tổng quan `GET /api/users/stats`. Khi Admin khóa, xóa hoặc đổi role, `AccountHub` đẩy `ForceLogout` tới các phiên của tài khoản đó; frontend kết nối lại hub khi access token đổi. Ảnh đại diện tải lên qua Media, User chỉ lưu URL; Series có CRUD, public list/detail và Author Studio. Notification có ba thao tác theo [hướng dẫn API](../services/JoyleeBook.Notifications.Api/README.md) và endpoint nội bộ `POST /internal/notifications`; hiện chỉ Community dùng endpoint này để báo kết quả xử lý report cho người báo cáo. Chức năng chương, tủ sách và cộng đồng tiếp tục phát triển trong các service sở hữu.

Redis có interface/implementation trong Series nhưng chưa được đăng ký hoặc gọi trong runtime. [RabbitMQ](RabbitMQ.md) đã tích hợp cho luồng ghi nhận tương tác (`interaction.recorded.v1`, mục 8); các luồng khác trong tài liệu đó vẫn là đề xuất. Không coi các hướng dẫn thiết kế này là chức năng đã triển khai.

Cách chạy và thêm service nằm trong [README](../README.md#new-service); bằng chứng theo từng lần chạy trong [Verification](Verification.md).

## 6. Report Series và Chapter

Community sở hữu báo cáo; Series/Chapters vẫn sở hữu nội dung. Frontend chỉ gửi lý do; Community gọi trực tiếp API public của Series/Chapters để xác minh nội dung còn công khai và lấy StoryId, tiêu đề, tác giả. `ContentReports` lưu StoryId tham chiếu Series.Id và snapshot tiêu đề/tác giả; không có FK hay truy vấn xuyên database. Unique index chặn báo cáo trùng cả khi request đồng thời. Danh sách không phụ thuộc service đích đang online.

Frontend gửi report tại trang Series/Chapter và xem ba tab ở trang `/reports` của app Admin qua Gateway. Admin/Censor kết luận báo cáo Series/Chapter (`Resolved`/`Dismissed`, kèm ghi chú). `Resolved` ẩn nội dung trước khi lưu trạng thái: Chapter chuyển `Locked`; Series chuyển `IsPublish = false` và Chapters khóa toàn bộ chapter chưa xóa của series. `Dismissed` không đổi nội dung. Nếu ẩn nội dung lỗi, report vẫn `Pending` và API trả 503 để có thể thử lại. Sau khi lưu, Community gửi thông báo `Moderation` cho người báo cáo (best-effort, không đưa ghi chú kiểm duyệt vào nội dung). Tên người dùng được frontend tra qua `GET /api/users/lookup`.

Khi tác giả xóa Series/Chapter, service sở hữu nội dung gọi Community để xóa report `Pending` tương ứng trong cùng transaction trước khi commit; report `Resolved`/`Dismissed` được giữ để audit. Series xóa report theo `StoryId`, gồm report của series và các chapter thuộc series. Nếu dọn report lỗi, thao tác xóa bị hủy và API trả 503 (Chapters/Series chưa xóa). Các endpoint nội bộ dùng `X-Gateway-Key` và Gateway không proxy `/internal/**`. Xem [contract và cấu hình](../services/JoyleeBook.Community.Api/README.md).

## 7. Gọi giữa các service

Các API được phép gọi nhau qua HTTP nhưng không tham chiếu project hay database của nhau. Mỗi client là typed `HttpClient` đọc `<Service>:BaseUrl` (giá trị localhost mặc định trong `appsettings.json`, Compose đặt `http://<service>:8080/`), timeout 3–5 giây, map lỗi mạng/HTTP sang lỗi `Unavailable` và không retry. Contract record khai báo riêng trong service gọi.

| Service gọi | Service đích | Mục đích | Danh tính gửi kèm | Khi đích lỗi |
|---|---|---|---|---|
| Library | Chapters `api/chapters/...` | Xác minh chapter khi lưu tiến độ | Ẩn danh | 503 |
| Library | Series `GET api/series/lookup?ids=` | Tiêu đề/ảnh bìa top series trong `/api/library/stats` | Ẩn danh (chỉ Series đã xuất bản) | Vẫn 200, `title` null |
| User | Authentication `api/auth/me/account`, `PUT api/auth/me/email` | Gộp thông tin tài khoản vào hồ sơ; đổi email | Chuyển tiếp header `Authorization` | GET: `account` null; đổi email: 503 và không lưu hồ sơ |
| Series | Chapters `GET api/chapters/series-stats?seriesIds=` | Số chapter cho Author Studio | `X-User-Id`/`X-User-Role` của tác giả | `metrics.chapterCount` null |
| Series | Community `GET api/ratings/series?ids=` | Đánh giá cho Author Studio | Ẩn danh | `metrics.averageRating` null |
| Community | Series/Chapters `api/series/{id}`, `api/chapters/{id}` | Xác minh đối tượng report | Ẩn danh | 503, không tạo report |
| Community | Notification `POST internal/notifications` | Báo kết quả xử lý report | `X-Gateway-Key` (không có `X-User-*`) | Bỏ qua, ghi log |
| Community | Series `PUT internal/series/{id}/hide`, Chapters `PUT internal/chapters/{id}/hide`, `PUT internal/chapters/series/{id}/hide` | Ẩn nội dung khi report `Resolved` | `X-Gateway-Key` | 503, report vẫn `Pending` |
| Chapters | Community `DELETE internal/reports/content/chapters/{id}` | Dọn report `Pending` trước khi xóa chapter | `X-Gateway-Key` | 503, không xóa chapter |
| Series | Community `DELETE internal/reports/content/series/{id}` | Dọn report `Pending` trước khi xóa series | `X-Gateway-Key` | 503, không xóa series |
| Export | Series `GET api/series/{id}` | Tiêu đề, mô tả, thể loại, ảnh bìa cho file xuất | Ẩn danh (truyện chưa xuất bản trả 404) | 503, không tạo file |
| Export | Chapters `POST internal/chapters/export-content` | Nội dung nhiều chương đã xuất bản (tối đa 300) | Ẩn danh (endpoint nội bộ, không qua Gateway) | 503, không tạo file |

`/internal/notifications` dùng chính `GatewayTrust:Key`. Gateway tự gắn khóa này khi proxy tới cluster `notification`, vì vậy Gateway tuyệt đối không được có route tới `/internal/**`. Các endpoint nội bộ hide/cleanup của Series, Chapters và Community tự xác minh `X-Gateway-Key`; Community gọi trực tiếp, không qua Gateway. `/internal/chapters/export-content` của Chapters chỉ trả chương đã xuất bản (dữ liệu vốn public qua `GET api/chapters/{id}`) và chưa xác minh khóa trust như phần còn lại của Chapters; endpoint chỉ an toàn trong mạng Compose.

Export (`services/JoyleeBook.Export.Api`, không database) nhận `POST /api/export/series/{id}` qua Gateway (policy `authenticated`, cluster có `ForwardGatewayTrust`), gọi Series rồi Chapters, tải ảnh bìa công khai (giới hạn 5 giây/5 MB, chỉ JPEG/PNG, lỗi thì bỏ bìa), chuyển HTML đã sanitize của chương thành mô hình block trung gian và dựng PDF (QuestPDF, font Noto Serif nhúng) hoặc EPUB 3 (ZipArchive + XmlWriter) trong bộ nhớ rồi trả `File(...)`. File không ghi tên tác giả vì Series chỉ lưu `AuthorId` và chưa có endpoint public tra tên.

Compose khai `depends_on` (`service_started`) theo chiều gọi nhưng không được tạo vòng: Community đã phụ thuộc Series nên Series không khai phụ thuộc Community. Mọi lời gọi chịu được service đích chưa sẵn sàng.

### Đổi email có xác minh

`UserAccounts.Email` luôn là email đã xác minh. Khi người dùng nhập email mới, Authentication kiểm tra email chưa thuộc tài khoản khác, lưu SHA-256 của token ngẫu nhiên 32 byte vào `EmailVerificationTokens` (hết hạn sau 30 phút, yêu cầu mới vô hiệu yêu cầu cũ) và gửi liên kết `{Frontend:Origin}/verify-email?token=...` tới **email mới** qua `EmailService` (SMTP; Development chưa cấu hình SMTP thì liên kết được ghi vào log Authentication). Email cũ vẫn dùng để đăng nhập/khôi phục mật khẩu cho tới khi trang `/verify-email` gọi `POST /api/auth/verify-email` (public, chỉ cần token). Lúc xác minh, Authentication kiểm tra lại email chưa bị chiếm (409) rồi mới đổi. Xóa email, hoặc nhập lại email hiện tại, áp dụng ngay và hủy yêu cầu đang chờ. Gửi lại cùng địa chỉ phải cách 60 giây, tối đa 5 yêu cầu mỗi giờ (429); gửi email thất bại trả 503 và không giữ token. Trang Blazor gọi API sau lần render tương tác đầu tiên để prerender không tiêu thụ token.

Đặt email mới hoặc xóa email đều phải gửi kèm `currentPassword` (nhập lại email hiện tại thì không): Authentication kiểm tra mật khẩu trước khi tạo token, nên access token bị lộ không đủ để chiếm quyền khôi phục mật khẩu. Sai mật khẩu trả 400 `errorCode = Account.InvalidPassword`; sai 5 lần trong 15 phút trả 429 `Account.PasswordAttemptsExceeded` (bộ đếm trong `IMemoryCache`, reset khi Authentication khởi động lại và không chia sẻ nếu chạy nhiều instance). Tài khoản tạo bằng Google chưa có mật khẩu nhận 400 `Account.PasswordNotSet` và phải tạo mật khẩu qua quên mật khẩu trước. Mật khẩu chỉ được User API chuyển tiếp trong mạng nội bộ, không lưu và không ghi log. Chưa gửi thông báo tới email cũ khi email đổi.

## 8. Ghi nhận tương tác bất đồng bộ (Analytics + RabbitMQ)

Admin theo dõi lượt đọc và lượt click mà việc ghi log không làm chậm phản hồi. Click trên phần tử có `data-jl-track` (và lượt mở chương trong trình đọc) chỉ được xếp hàng trong circuit Blazor (`IInteractionTracker`); tracker gửi nền từng lô tới `POST /api/analytics/events`, không hiện lỗi cho người đọc. Analytics API chỉ kiểm tra rồi publish `interaction.recorded.v1` lên exchange `joyleebook.events` (publisher confirms + `mandatory`) và trả 202, không ghi database trong request. `InteractionConsumerWorker` đọc queue `joyleebook.analytics.interactions`, ghi AnalyticsDb theo lô và chỉ ack sau khi commit; database mất kết nối thì message được trả lại queue; message sai hợp đồng, hoặc vẫn ghi lỗi sau 5 lần khi database kết nối được, đi sang dead-letter. Admin xem kết quả ở trang `/interactions` của app Admin (`GET /api/analytics/summary`). Chi tiết hợp đồng, cấu hình và giới hạn: [Analytics API](../services/JoyleeBook.Analytics.Api/README.md).
