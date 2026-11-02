# Kiến trúc Frontend

> Đã triển khai theo mục 6. Khi đổi cấu trúc frontend, cập nhật cùng lúc `AGENTS.md`, `docs/Architecture.md`, `README.md`, `docker-compose.yml` và `JoyleeBook.sln`.

## 1. Ý tưởng chính

Tách frontend theo **đối tượng người dùng** thành 2 app Blazor, cùng dùng chung 1 thư viện:

| Project | Người dùng | Chức năng | Port |
|---|---|---|---|
| `JoyleeBook.Public` | Khách, Reader, Author | Đọc truyện, tài khoản, hồ sơ, bình luận, **Author Studio** | 5080 |
| `JoyleeBook.Admin` | Admin, Censor | Quản lý user (`/users`), thể loại (`/genres`), báo cáo vi phạm (`/reports`) | 5082 |
| `JoyleeBook.Web.Shared` | — | Razor Class Library dùng chung cho hai app | — |

Studio ở lại Public vì Reader lên Author ngay trong app; tách ra thì phải đăng nhập lại.

```
Trình duyệt ──▶ Public / Admin (Blazor Server) ──▶ Gateway ──▶ APIs
                       └── cùng dùng JoyleeBook.Web.Shared
```

Quy tắc:

- Chỉ server Blazor gọi Gateway. Trình duyệt không gọi Gateway, token không xuống trình duyệt. Vì vậy bỏ `api-client.js` và health check từ trình duyệt; Gateway không cần CORS cho frontend nữa.
- Hai app chỉ tham chiếu `Shared`, không tham chiếu nhau, không tham chiếu project API. Link qua lại giữa hai app dùng URL tuyệt đối từ cấu hình `Apps:PublicUrl`/`Apps:AdminUrl` (`AppLinksOptions`).
- Frontend không có database. Phiên đăng nhập giữ trong bộ nhớ của từng app (xem mục 4).

## 2. Cấu trúc thư mục

```
frontend/
├── JoyleeBook.Web.Shared/        # Razor Class Library (Microsoft.NET.Sdk.Razor)
│   ├── Auth/                     # SessionStore, LoginCodeStore, AccountEndpoints, policy, AuthenticationService
│   ├── Clients/                  # Gọi API qua Gateway
│   │   └── Interfaces/
│   ├── Components/               # Joylee*, LoginPanel, AccountMenu, AuthRedirect, ThemePicker, LanguagePicker
│   ├── Configuration/            # GatewayOptions, AppLinksOptions
│   ├── Extensions/               # AddJoyleeWebShared/Gateway/Authentication/Clients, MapCultureEndpoint
│   ├── Http/                     # IApiClient, ApiClient, LocalUrl
│   ├── Localization/             # Đa ngôn ngữ
│   ├── Models/                   # DTO request/response
│   ├── Resources/Translations/   # Bản dịch vi/en tách theo khu vực (embedded resource)
│   ├── Theme/                    # Theme MudBlazor, ThemeState
│   ├── wwwroot/                  # tokens/base/layout/mud-overrides/auth.css, theme/time-zone/google-sign-in/download.js
│   └── Design-System.md
│
├── JoyleeBook.Public/            # App Reader + Studio
│   ├── Program.cs
│   ├── Components/
│   │   ├── App.razor, Routes.razor
│   │   ├── Layout/               # MainLayout, ReaderLayout, AuthorStudioLayout, Header, NavMenu…
│   │   ├── Pages/                # Account, Series, Chapter, User, Studio, AccessDenied, Error
│   │   └── Shared/               # Component chỉ app này dùng (SeriesCard, CommentSection…)
│   ├── ViewModels/               # Model cho form
│   └── wwwroot/                  # site.css, reader-progress.js
│
└── JoyleeBook.Admin/             # App quản trị
    ├── Program.cs
    ├── Components/
    │   ├── App.razor, Routes.razor
    │   ├── Layout/               # AdminLayout, BlankLayout (login, access denied, lỗi)
    │   └── Pages/                # Home (/), Account, Users, Genres, Reports, AccessDenied, Error
    ├── ViewModels/
    └── wwwroot/
```

Thư mục `Services/` (logic UI không gọi HTTP) tạo khi app cần; hiện chưa app nào có.

## 3. Mỗi thư mục dùng để làm gì

### Trong `JoyleeBook.Web.Shared`

| Thư mục | Chức năng | Ví dụ |
|---|---|---|
| `Clients/` | Mỗi class gọi một API qua Gateway, trả `ApiResponse<T>`. Page gọi client, không tự viết URL. Interface đặt ở `Clients/Interfaces`. | `SeriesClient`, `ChapterClient`, `UserClient` |
| `Http/` | Gửi HTTP, xử lý lỗi, tự gắn Bearer token và refresh khi sắp hết hạn. | `ApiClient`, `LocalUrl` |
| `Auth/` | Lưu phiên phía server, endpoint hoàn tất đăng nhập, cho Blazor biết ai đang đăng nhập và có role gì. | `SessionStore`, `LoginCodeStore`, `AccountEndpoints`, `JoyleeAuthenticationStateProvider`, `UserSession`, `AuthenticationService`, `AccountSessionMonitor`, `AuthorizationPolicies` |
| `Configuration/` | Class đọc cấu hình từ `appsettings`. | `GatewayOptions` (`Gateway`), `AppLinksOptions` (`Apps`) |
| `Extensions/` | Đăng ký service và endpoint dùng chung, gọi từ `Program.cs` của từng app. | `AddJoyleeWebShared()`, `AddJoyleeGateway()`, `AddJoyleeAuthentication()`, `MapCultureEndpoint()`, `MapAccountEndpoints()` |
| `Models/` | DTO khớp contract của API. Chỉ chứa dữ liệu, không chứa logic. | `SeriesResponse`, `CreateSeriesRequest` |
| `Localization/` | Dịch `vi`/`en`, dùng `@T["..."]`. Bản dịch nằm trong `Resources/Translations/<Khu vực>/<Nhóm>.json` (embedded resource, mỗi file có dạng `{ "vi": {...}, "en": {...} }`); `JsonTranslationCatalog` gộp tất cả file và báo lỗi khi một key bị khai báo ở hai file. Thư mục: `Shared` (chung, layout, validation), `Account` (đăng nhập, hồ sơ, điều khoản tác giả), `Reader` (trang công khai và độc giả), `Studio` (Author Studio), `Admin`. Thêm key mới vào file khớp với tiền tố của key, nhớ thêm cả `vi` lẫn `en`. | `IAppLocalizer`, `JsonTranslationCatalog` |
| `Theme/` | Theme MudBlazor, palette và trạng thái sáng/tối. Token `--jl-*` ở `wwwroot/css/tokens.css`. | `JoyleeTheme`, `ThemeState` |
| `Components/` | Component cả hai app dùng. Nhận dữ liệu qua `[Parameter]`. | `JoyleeButton`, `JoyleeDialog`, `LoginPanel`, `AccountMenu`, `AuthRedirect`, `ThemePicker`, `LanguagePicker` |
| `wwwroot/` | CSS/JS dùng chung, app nạp qua `_content/JoyleeBook.Web.Shared/...`. | `css/tokens.css`, `css/layout.css`, `css/auth.css`, `js/theme.js`, `js/google-sign-in.js`, `js/download.js` (tải file nhị phân từ `DotNetStreamReference`) |

### Trong mỗi app (`Public`, `Admin`)

| Thư mục | Chức năng | Ví dụ |
|---|---|---|
| `Program.cs` | Đăng ký service và cấu hình app. Không chứa logic. | |
| `Components/App.razor` | Khung HTML, nạp CSS/JS. | |
| `Components/Routes.razor` | Định tuyến, chặn trang cần đăng nhập, đặt provider MudBlazor **một lần**. | `AuthorizeRouteView` |
| `Components/Layout/` | Khung trang: header, menu, footer. **Không kiểm tra quyền.** | `MainLayout`, `AdminLayout`, `BlankLayout` |
| `Components/Pages/` | Các trang, chia theo tính năng. Trang gọi client và ghép component. | `Series/Detail.razor` |
| `Services/` | Logic phía giao diện, không gọi HTTP trực tiếp. | `ReaderProgressService` |
| `ViewModels/` | Model cho form, kèm validate. | `ProfileViewModel`, `UserViewModel` |
| `wwwroot/` | CSS/JS riêng của app. | `reader-progress.js` |

## 4. Đăng nhập và phân quyền

### 4.1. Nguyên tắc

Blazor Server chỉ có HTTP request ở lần mở trang đầu; sau đó mọi thao tác chạy qua WebSocket (circuit). Cookie chỉ ghi được bằng `Set-Cookie` của một HTTP response, nên **code trong circuit không ghi được cookie**. Thiết kế dưới đây chỉ cần một HTTP request lúc đăng nhập; mọi thay đổi khác trong phiên (refresh, đổi role, đăng xuất) được cập nhật ở server.

- Dùng **cookie authentication chuẩn** của ASP.NET Core với `SessionStore` (`ITicketStore`). Cookie chỉ chứa **khóa phiên** đã mã hóa.
- Phiên (claims, access token, refresh token, thời hạn) nằm trong `SessionStore` **in-memory** của từng app.
- Circuit đổi token hoặc role thì chỉ cập nhật `SessionStore` và báo cho Blazor, không cần ghi lại cookie.

### 4.2. Thành phần

| Thành phần | Nhiệm vụ |
|---|---|
| `SessionStore` | Implement `ITicketStore` trên `IMemoryCache`. Khóa = session id (claim `jl:sid`). Hết hạn cùng refresh token. Khóa refresh theo từng phiên để nhiều tab không refresh trùng. |
| `LoginCodeStore` | Mã ngẫu nhiên dùng **một lần**, sống **30 giây**, trỏ tới kết quả đăng nhập vừa lấy từ Gateway. |
| `AccountEndpoints` | Minimal API `POST /account/complete` (form `code`, `returnUrl` kèm antiforgery token). Mỗi app gọi `app.MapAccountEndpoints(loginPath)`. |
| `LoginCompletionForm` | Component trong `Components/`: form ẩn có `<AntiforgeryToken />`, tự submit bằng `joyleeAccount.submit` (`js/account.js`) khi circuit nhận được mã. |
| `JoyleeAuthenticationStateProvider` | Kế thừa `RevalidatingServerAuthenticationStateProvider`. Framework đặt trạng thái ban đầu từ cookie; circuit gọi `SetSession`/`SetAnonymous` khi phiên thay đổi; mỗi phút kiểm tra lại: phiên không còn thì coi như đăng xuất, role đổi ở tab khác thì cập nhật claims. |
| `UserSession` | Scoped: đọc session id từ trạng thái đăng nhập, lấy access token còn hạn từ `SessionStore` (tự refresh khi còn dưới 1 phút). |
| `ApiClient` | Typed `HttpClient` tới Gateway, gắn Bearer token qua `UserSession`, gặp 401 thì refresh một lần rồi gửi lại. Typed client được tạo trong scope của circuit nên không cần `DelegatingHandler` hay `CircuitServicesAccessor`. |
| `AuthenticationService` | Facade cho UI (`IsSignedIn`, `Role`, `SignInAsync`, `SignOutAsync`, `ApplySessionAsync`…). |
| `AccountSessionMonitor` | Nghe `hubs/account` của Authentication API, lấy token mới mỗi lần kết nối lại; khi bị khóa/xóa thì xóa phiên trong `SessionStore`. |

Đăng ký bằng `AddJoyleeGateway(configuration)` và `AddJoyleeAuthentication(cookieName, loginPath)`; pipeline gọi `UseForwardedHeaders`, `UseAuthentication`, `UseAuthorization` trước `UseAntiforgery`.

Component và page **không dùng `HttpContext`**; chỉ dùng `AuthenticationStateProvider` và client.

### 4.3. Các luồng

**Đăng nhập (mật khẩu hoặc Google):**

```
Trang Login (MudBlazor, interactive)
  → circuit gọi Gateway /api/auth/sign-in (hoặc /api/auth/google)
  → LoginCodeStore.Issue(kết quả) → code
  → render LoginCompletionForm → trình duyệt submit form (code, returnUrl, antiforgery token)
POST /account/complete  (HTTP request thật)
  → kiểm tra antiforgery (sai thì về trang đăng nhập)
  → LoginCodeStore.Redeem(code) → tạo phiên trong SessionStore (bỏ phiên cũ nếu có)
  → SignInAsync(cookie chứa khóa phiên) → redirect returnUrl
```

`returnUrl` chỉ nhận đường dẫn nội bộ (`LocalUrl.IsLocal`). Mã sai hoặc hết hạn thì quay lại trang đăng nhập. Endpoint chỉ nhận POST có antiforgery token của chính trình duyệt đã đăng nhập, nên không thể gửi link chứa mã của tài khoản khác để ép người dùng vào tài khoản đó (login CSRF). Trang reload một lần sau khi đăng nhập là chấp nhận được.

**Trang mặc định theo role:** không có `returnUrl` thì Public mở trang chủ `/`, Admin mở `/`. Tài khoản Admin/Censor có thể đăng nhập bình thường tại Public và dùng các tính năng (Studio, hồ sơ, đọc truyện...) kèm nút chuyển sang trang Admin. App Admin chỉ dành cho Admin/Censor; nếu Reader/Author đăng nhập ở Admin thì `LoginPanel` gọi `OtherAppLoginUrl` để chuyển sang trang login của Public (`/login?from=admin&username=...`).

| Đăng nhập ở | Reader/Author | Admin/Censor |
|---|---|---|
| Public | Trang chủ (hoặc `returnUrl`) | Trang chủ Public (hoặc `returnUrl`); có link "Quản trị" sang Admin |
| Admin | Trang đăng nhập Public | Trang quản trị (hoặc `returnUrl`) |

**Refresh token:** `SessionStore` gọi `/api/auth/refresh`, ghi cặp token mới vào phiên. Authentication API xoay vòng refresh token và thu hồi cả phiên nếu token cũ bị dùng lại, nên phiên chỉ được refresh ở một nơi (khóa theo session id) và request refresh không bị hủy giữa chừng.

**Reader lên Author:** `POST /api/auth/me/become-author` đã trả cặp token mới có role Author và thu hồi phiên cũ. Circuit thay token và claims trong `SessionStore`, rồi `SetAuthenticationState`. Studio mở ngay, không reload, không đăng nhập lại.

**Đăng xuất:** circuit gọi Gateway `/api/auth/sign-out` để thu hồi refresh token, xóa phiên trong `SessionStore` rồi `SetAnonymous`. Cookie còn lại trỏ tới phiên không tồn tại nên request sau coi như chưa đăng nhập; không cần endpoint POST và antiforgery. Các tab khác mất phiên ở lần kiểm tra lại kế tiếp (tối đa 1 phút).

**Bị khóa/xóa tài khoản:** `AccountSessionMonitor` nhận sự kiện, xóa phiên trong `SessionStore`, hiện thông báo và chuyển về trang đăng nhập. Cookie còn lại trỏ tới phiên không tồn tại nên request sau coi như chưa đăng nhập.

### 4.4. Phân quyền

Chặn trang bằng `[Authorize]` và `AuthorizeRouteView`, không tự kiểm tra role trong từng trang hay layout. Policy đặt trong `_Imports.razor` của thư mục khi cả thư mục cùng quyền (Studio, Admin); các attribute cộng dồn theo kiểu AND. Policy khai báo ở `Web.Shared/Auth/AuthorizationPolicies`:

| Policy | Role | Dùng cho |
|---|---|---|
| `CanManageSeries` | Admin, Author | `Public/Pages/Studio` |
| `CanModerate` | Admin, Censor | Toàn bộ app Admin; trang mặc định của Censor là `Reports` |
| `CanManageUsers` | Admin | `Admin/Pages/Users`, `Genres` |

- Chưa đăng nhập thì về `/login?returnUrl=...`; đã đăng nhập nhưng thiếu quyền thì về `/access-denied` (layout chung, không hiện khung của khu vực bị chặn). Request HTTP do cookie handler chuyển hướng (`LoginPath`, `AccessDeniedPath`); điều hướng trong circuit do `AuthRedirect` trong `NotAuthorized` xử lý.
- Policy ở frontend chỉ để ẩn/chặn giao diện. Quyền thật vẫn do Gateway (route policy) và API (nghiệp vụ, quyền sở hữu) quyết định.

### 4.5. Hai app chạy song song

- Cookie không phân biệt port, nên mỗi app dùng **tên cookie auth riêng**: `JoyleeBook.Public.Session`, `JoyleeBook.Admin.Session`. Cookie ngôn ngữ `.AspNetCore.Culture` dùng chung là chấp nhận được.
- Cookie auth: `HttpOnly`, `SameSite=Lax`, `Secure` khi chạy HTTPS (qua `X-Forwarded-Proto` sau reverse proxy), hết hạn cùng refresh token lúc đăng nhập (phiên tối đa 7 ngày), không sliding.
- App Admin đăng nhập bằng username/mật khẩu, không có Google và đăng ký, nên không cần thêm origin `5082` vào Google Client ID. Muốn bật Google cho Admin thì truyền `GoogleClientId` cho `LoginPanel` và thêm origin vào **Authorized JavaScript origins**.

### 4.6. Giới hạn đã chấp nhận

- **Restart app thì mất phiên**, người dùng đăng nhập lại. App chỉ restart khi deploy/rebuild.
- Mỗi app chỉ chạy **một instance** vì `SessionStore` và `LoginCodeStore` nằm trong bộ nhớ.
- Không giữ refresh token trong cookie làm dự phòng: token bị xoay vòng trong circuit nên bản trong cookie sẽ cũ, dùng lại sẽ khiến API thu hồi cả phiên.
- Nếu sau này cần giữ phiên qua restart hoặc chạy nhiều instance: thay `IMemoryCache` bằng `IDistributedCache` (Redis). Redis chỉ chứa phiên, không chứa dữ liệu nghiệp vụ.

Cách này thay cho cơ chế cũ (`AuthTicketStore`, `CookieAuthSessionStore`, `AuthCookies`, `/auth/session*`, `auth-session.js`), đã gỡ ở bước 5.

## 5. Quy tắc viết code

- Gọi API: page → `Client` → `ApiClient` → Gateway.
- Trang dài thì tách code sang `.razor.cs`.
- Component chỉ một trang dùng thì đặt cạnh trang đó. Nhiều trang trong một app dùng thì đặt ở `Components/Shared` của app. Cả hai app dùng thì đưa vào `Web.Shared`.
- Đặt tên: `XxxClient` (gọi API), `XxxService` (logic UI), `XxxViewModel` (form), `XxxOptions` (cấu hình).

## 6. Các bước chuyển đổi

Mỗi bước là một PR riêng, build và chạy được trước khi sang bước sau.

1. **Dọn dẹp app hiện tại:** thêm trang `Error`, đưa provider lên `Routes.razor`, xóa file rỗng, `api-client.js` và health check trên `Home.razor`.
2. **Đổi tên app hiện tại thành `JoyleeBook.Public`:** project, namespace, Dockerfile, `docker-compose.yml`, `JoyleeBook.sln`. Làm sớm để các bước sau không phải đổi namespace hai lần.
3. **Tạo `JoyleeBook.Web.Shared`:** chuyển `Models` (tách các `*ViewModel` sang `ViewModels/` của app), `Localization`, `Theme`, component design system `Joylee*`, `ThemePicker`, `LanguagePicker` và CSS/JS dùng chung; sửa đường dẫn asset sang `_content/JoyleeBook.Web.Shared/...`. Component còn phụ thuộc `IAuthenticationService` (`AccountMenu`, `AccountSessionWatcher`) ở lại Public tới bước 5.
4. **Đổi `Services/*Service` gọi API thành `Clients/*Client`** và chuyển sang `Shared`, cùng `Http/IApiClient` và `AddJoyleeClients()`. Phần cài đặt `ApiClient` còn dùng cơ chế ticket nên ở lại Public tới bước 5.
5. **Chuẩn hóa đăng nhập theo mục 4**, chia hai phần:
   - 5a: `SessionStore`, `LoginCodeStore`, `/account/complete`, `JoyleeAuthenticationStateProvider`, `UserSession`, `ApiClient`/`AuthenticationService`/`AccountSessionMonitor` chuyển sang `Shared`; bỏ cơ chế ticket.
   - 5b: `[Authorize]` + `AuthorizeRouteView` + policy + trang `AccessDenied`; bỏ kiểm tra quyền trong `AdminLayout`, `AuthorStudioLayout` và trang Studio. Kiểm tra role còn sót trong các trang Admin được dọn khi chuyển sang app Admin ở bước 6.
6. **Tạo `JoyleeBook.Admin`:** chuyển các trang Admin sang (route bỏ tiền tố `/admin`: `/users`, `/genres`, `/reports`), dọn kiểm tra role còn sót, thêm `/` chuyển hướng theo role, `BlankLayout`, `AccessDenied`, Dockerfile (build context là solution root, có `/health/live`), service Docker `admin` port 5082, thêm vào `JoyleeBook.sln`. Form đăng nhập thành `LoginPanel`, `AccountMenu` và CSS auth/layout chuyển sang `Shared`; link chéo giữa hai app qua `Apps:*`.
7. **Cập nhật tài liệu:** `AGENTS.md`, `Architecture.md`, `README.md`, `Deploy.md` (tên miền `admin.<domain>`, Caddy, `Apps__*`), README của từng app, `Design-System.md`.
