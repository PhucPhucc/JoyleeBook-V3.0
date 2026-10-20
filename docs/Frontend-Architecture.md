# Kiến trúc Frontend (đề xuất)

> Tài liệu đề xuất. Frontend hiện tại vẫn là một app `frontend/JoyleeBook.Web`. Khi chuyển đổi, cập nhật `AGENTS.md`, `docs/Architecture.md`, `README.md` và `docker-compose.yml`.

## 1. Ý tưởng chính

Tách frontend theo **đối tượng người dùng** thành 2 app Blazor, cùng dùng chung 1 thư viện:

| Project | Người dùng | Chức năng | Port |
|---|---|---|---|
| `JoyleeBook.Public` | Khách, Reader, Author | Đọc truyện, tài khoản, hồ sơ, bình luận, **Author Studio** | 5080 |
| `JoyleeBook.Admin` | Admin, Censor | Quản lý user, thể loại, báo cáo vi phạm | 5082 |
| `JoyleeBook.Web.Shared` | — | Code dùng chung cho hai app | — |

Studio ở lại Public vì Reader lên Author ngay trong app; tách ra thì phải đăng nhập lại.

```
Trình duyệt ──▶ Public / Admin (Blazor Server) ──▶ Gateway ──▶ APIs
                       └── cùng dùng JoyleeBook.Web.Shared
```

Quy tắc:

- Chỉ server Blazor gọi Gateway. Trình duyệt không gọi Gateway, token không xuống trình duyệt.
- Hai app chỉ tham chiếu `Shared`, không tham chiếu nhau, không tham chiếu project API.
- Frontend không có database.

## 2. Cấu trúc thư mục

```
frontend/
├── JoyleeBook.Web.Shared/        # Thư viện dùng chung
│   ├── Clients/                  # Gọi API qua Gateway
│   ├── Http/                     # ApiClient, gắn token
│   ├── Auth/                     # Đăng nhập, phân quyền
│   ├── Configuration/            # Class cấu hình
│   ├── Models/                   # DTO request/response
│   ├── Localization/             # Đa ngôn ngữ
│   ├── Theme/                    # Theme MudBlazor
│   ├── Components/               # UI dùng chung
│   └── wwwroot/                  # CSS/JS dùng chung
│
├── JoyleeBook.Public/            # App Reader + Studio
│   ├── Program.cs
│   ├── Components/
│   │   ├── App.razor, Routes.razor
│   │   ├── Layout/               # MainLayout, ReaderLayout, StudioLayout
│   │   └── Pages/                # Account, Series, Chapters, Me, Studio
│   ├── Services/                 # Logic UI
│   ├── ViewModels/               # Model cho form
│   └── wwwroot/
│
└── JoyleeBook.Admin/             # App quản trị
    ├── Program.cs
    ├── Components/
    │   ├── App.razor, Routes.razor
    │   ├── Layout/               # AdminLayout
    │   └── Pages/                # Account, Users, Genres, Reports
    ├── Services/
    ├── ViewModels/
    └── wwwroot/
```

## 3. Mỗi thư mục dùng để làm gì

### Trong `JoyleeBook.Web.Shared`

| Thư mục | Chức năng | Ví dụ |
|---|---|---|
| `Clients/` | Mỗi class gọi một API qua Gateway, trả `ApiResponse<T>`. Page gọi client, không tự viết URL. | `SeriesClient`, `ChapterClient`, `UserClient` |
| `Http/` | Gửi HTTP, xử lý lỗi, tự gắn Bearer token và refresh khi hết hạn. | `ApiClient`, `GatewayTokenHandler` |
| `Auth/` | Đăng nhập/đăng xuất, lưu token phía server, cho Blazor biết ai đang đăng nhập và có role gì. | `TokenStore`, `JoyleeAuthenticationStateProvider`, `AuthorizationPolicies` |
| `Configuration/` | Class đọc cấu hình từ `appsettings`. | `GatewayOptions`, `AuthOptions` |
| `Models/` | DTO khớp contract của API. Chỉ chứa dữ liệu, không chứa logic. | `SeriesResponse`, `CreateSeriesRequest` |
| `Localization/` | Dịch `vi`/`en`, dùng `@T["..."]`. | `IAppLocalizer`, `translations.json` |
| `Theme/` | Theme MudBlazor và token màu `--jl-*`. | `JoyleeTheme` |
| `Components/` | Component cả hai app dùng. Nhận dữ liệu qua `[Parameter]`. | `JoyleeButton`, `JoyleeDialog`, `AccountMenu`, `ThemePicker` |
| `wwwroot/` | CSS/JS dùng chung. | `tokens.css`, `theme.js` |

### Trong mỗi app (`Public`, `Admin`)

| Thư mục | Chức năng | Ví dụ |
|---|---|---|
| `Program.cs` | Đăng ký service và cấu hình app. Không chứa logic. | |
| `Components/App.razor` | Khung HTML, nạp CSS/JS. | |
| `Components/Routes.razor` | Định tuyến, chặn trang cần đăng nhập, đặt provider MudBlazor **một lần**. | `AuthorizeRouteView` |
| `Components/Layout/` | Khung trang: header, menu, footer. **Không kiểm tra quyền.** | `MainLayout`, `AdminLayout` |
| `Components/Pages/` | Các trang, chia theo tính năng. Trang gọi client và ghép component. | `Series/Detail.razor` |
| `Services/` | Logic phía giao diện, không gọi HTTP trực tiếp. | `ReaderProgressService` |
| `ViewModels/` | Model cho form, kèm validate. | `LoginViewModel`, `EditProfileViewModel` |
| `wwwroot/` | CSS/JS riêng của app. | `reader-progress.js` |

## 4. Đăng nhập và phân quyền

- Dùng **cookie authentication chuẩn** của ASP.NET Core. Cookie chỉ giữ phiên đăng nhập; token lưu phía server trong `TokenStore`.
- `GatewayTokenHandler` tự gắn token khi gọi Gateway và tự refresh khi token sắp hết hạn.
- Chặn trang bằng `[Authorize]`, không tự kiểm tra role trong từng trang:

| Policy | Role | Dùng cho |
|---|---|---|
| `CanManageSeries` | Admin, Author | `Public/Pages/Studio` |
| `CanModerate` | Admin, Censor | Toàn bộ app Admin |
| `CanManageUsers` | Admin | `Admin/Pages/Users`, `Genres` |

- Hai app chạy cùng `localhost` nên phải dùng **tên cookie khác nhau**.

Cách này thay cho cơ chế hiện tại (`AuthTicketStore`, `/auth/session*`, `auth-session.js`).

## 5. Quy tắc viết code

- Gọi API: page → `Client` → `ApiClient` → Gateway.
- Trang dài thì tách code sang `.razor.cs`.
- Component chỉ một trang dùng thì đặt cạnh trang đó. Nhiều trang trong một app dùng thì đặt ở `Components/Shared` của app. Cả hai app dùng thì đưa vào `Web.Shared`.
- Đặt tên: `XxxClient` (gọi API), `XxxService` (logic UI), `XxxViewModel` (form), `XxxOptions` (cấu hình).

## 6. Các bước chuyển đổi

1. **Dọn dẹp app hiện tại:** thêm trang `Error`, đưa provider lên `Routes.razor`, xóa file rỗng và `api-client.js`.
2. **Tạo `JoyleeBook.Web.Shared`:** chuyển `Models`, `Localization`, `Theme`, component dùng chung; đổi `Services/*Service` thành `Clients/*Client`.
3. **Chuẩn hóa đăng nhập:** cookie auth + `TokenStore` + `[Authorize]`; bỏ cơ chế ticket.
4. **Đổi tên app hiện tại thành `JoyleeBook.Public`.**
5. **Tạo `JoyleeBook.Admin`:** chuyển các trang Admin sang, thêm service Docker port 5082.
6. **Cập nhật tài liệu:** `AGENTS.md`, `Architecture.md`, `README.md`.
