# Frontend i18n audit

Ngày rà soát: 2026-10-09  
Phạm vi: `frontend/JoyleeBook.Web`, không bao gồm văn bản do người dùng nhập hoặc trả về từ API.

## Kết luận

Frontend hiện chưa có cơ chế localization. Text hiển thị đang nằm trực tiếp trong Razor/C#, gồm cả `PageTitle`, label, placeholder, tooltip, `aria-label`, empty/loading/error state, dialog, snackbar và validation. Vì vậy chỉ thay text trong markup sẽ không đủ để tạo giao diện English hoàn chỉnh.

Đã tìm thấy text cần đưa vào resource tại:

- 39 component Razor trong `Components`, cùng `Routes.razor`.
- 13 file C# (model validation, nhãn trạng thái, lỗi client-side/runtime).
- `wwwroot/js/api-client.js` (trạng thái health do JavaScript tự render).
- `App.razor` có `lang="vi"` cố định, cần đồng bộ theo culture đang chọn.
- 16 vị trí có định dạng ngày/số cố định theo Việt Nam, cần theo `CurrentCulture`.

CSS không có pseudo-element nào chứa text hiển thị; không có mục i18n cần chuyển trong CSS.

## Danh mục Razor đầy đủ

Mỗi dòng bên dưới là một file có ít nhất một literal hiển thị cần đưa vào resource. Cột `Nội dung` bao quát cả text trực tiếp, attribute hiển thị được (`title`, `aria-label`, `Label`, `Placeholder`, `HelperText`) và template/snackbar/dialog trong khối `@code` của file đó.

| Khu vực | File | Nội dung cần localize |
|---|---|---|
| Router | `Routes.razor` | Trang không tìm thấy, link quay lại danh sách. |
| Layout | `Components/Layout/AdminLayout.razor` | Trạng thái boot, menu/quyền Admin, navigation, tooltip/ARIA, đăng xuất và lỗi đăng xuất. |
| Layout | `Components/Layout/AuthorStudioLayout.razor` | Trạng thái boot, khu vực Author Studio, navigation, nhãn chức năng sắp có, đăng xuất và lỗi đăng xuất. |
| Layout | `Components/Layout/Footer.razor` | Tagline và slogan. |
| Layout | `Components/Layout/Header.razor` | Nhãn thương hiệu/ARIA, Studio, quản trị, báo cáo, tài khoản, đăng ký/đăng nhập/đăng xuất và snackbar kết quả. |
| Layout | `Components/Layout/MainLayout.razor` | Skip link `Đến nội dung chính`. |
| Layout | `Components/Layout/NavMenu.razor` | Nhãn navigation và `Bộ truyện`. |
| Layout | `Components/Layout/ThemePicker.razor` | Hai nhãn đổi giao diện sáng/tối. |
| Account | `Components/Pages/Account/Login.razor` | `PageTitle`, lời dẫn, heading, label/help form, loading, link, các lỗi đăng nhập theo HTTP status. |
| Account | `Components/Pages/Account/Register.razor` | `PageTitle`, lời dẫn, heading, label/help form, loading, link, các lỗi đăng ký theo HTTP status. |
| Health | `Components/Pages/Home.razor` | `PageTitle`, heading/mô tả, trạng thái kiểm tra, label API và nút refresh. |
| Series | `Components/Pages/Series/Index.razor` | `PageTitle`, hero, search/filter/status, empty/error/result/pagination state và fallback error. |
| Series | `Components/Pages/Series/Detail.razor` | `PageTitle`, breadcrumb, trạng thái publish/rating, metadata, introduction, tabs, search/sort/filter chapter, error/empty/load-more state và fallback error. |
| Chapter reader | `Components/Pages/Chapter/Read.razor` | `PageTitle`, reader toolbar và ARIA, chapter navigation, loading/error, metadata (từ/phút đọc), publish state, bookmark/settings snackbar. |
| Studio chapter | `Components/Pages/Studio/Chapter/Create.razor` | `PageTitle`, heading, form label/helper/button, trạng thái save và lỗi/thông báo. |
| Studio series | `Components/Pages/Studio/Series/Create.razor` | `PageTitle`, upload cover, validation/help/form, publish status, button/loading/error/toast. |
| Studio series | `Components/Pages/Studio/Series/Detail.razor` | `PageTitle`, heading/action, status, metadata, empty/error and delete dialog/toast. |
| Studio series | `Components/Pages/Studio/Series/Edit.razor` | `PageTitle`, edit form, upload helpers, status, cancel/save/delete dialog, error/toast. |
| Studio series | `Components/Pages/Studio/Series/Index.razor` | `PageTitle`, header, filter/search/sort/pagination, empty/error/load state. |
| Admin users | `Components/Pages/Admin/Users/Index.razor` | `PageTitle`, heading/summary/table headers, search/filter, role/status labels, action tooltip, dialog/toast/error/empty state. |
| Admin users | `Components/Pages/Admin/Users/Detail.razor` | `PageTitle`, profile metadata, status/action labels, dialog/toast/error/not-found state. |
| Admin users | `Components/Pages/Admin/Users/UserEditorDialog.razor` | Dialog heading/description, field labels, role labels, save/cancel and error. |
| Admin genres | `Components/Pages/Admin/Genres/Index.razor` | `PageTitle`, heading/summary/table headers, search, responsive `DataLabel`, tooltips, empty/error state, editor/delete dialog and snackbar. |
| Admin genres | `Components/Pages/Admin/Genres/GenreEditorDialog.razor` | Dialog titles/description, field labels/help, submit/cancel, error. |
| Admin reports | `Components/Pages/Admin/Reports.razor` | Heading, filter states, loading/empty/error, report metadata, pagination and status/target labels. |
| Shared | `Components/Shared/ChapterItem.razor` | Chapter ARIA, new/read state and all relative-time templates. |
| Shared | `Components/Shared/CommentSection.razor` | Discussion/comment heading, composer, placeholder, all CRUD/report actions, report form, loading/empty/error state, confirmation dialog, snackbars, chapter fallback and relative-time/edit label. |
| Shared | `Components/Shared/JoyleeButton.razor` | Loading ARIA label. |
| Shared | `Components/Shared/JoyleeCover.razor` | Cover alt/fallback ARIA and fallback text. |
| Shared | `Components/Shared/JoyleeDataGrid.razor` | No-record state and default title. |
| Shared | `Components/Shared/JoyleeDialog.razor` | Default confirm/cancel/submit text. |
| Shared | `Components/Shared/JoyleeFeedback.razor` | Retry action. |
| Shared | `Components/Shared/JoyleeSearchField.razor` | Default search label. |
| Shared | `Components/Shared/ReadingBookCard.razor` | Author prefix and read action. |
| Shared | `Components/Shared/ReportContentButton.razor` | Report action, dialog title and completion snackbar. |
| Shared | `Components/Shared/ReportContentDialog.razor` | Report form, validation/error, cancel/send/loading state. |
| Shared series | `Components/Shared/Series/SeriesSkeleton.razor` | Loading ARIA label. |
| Shared series | `Components/Shared/Series/SeriesCard.razor` | Publish status, missing-description fallback, updated label, action ARIA/menu. |
| Shared series | `Components/Shared/Series/AuthorSeriesCard.razor` | Publish/draft status, dates, missing-description fallback, metrics, future-state tooltips/actions. |
| Shared series | `Components/Shared/Series/SeriesCommunityPanel.razor` | Rating heading/count/hint/action, logged-out hint and rating success/error snackbars. |

## Text ngoài Razor

| File | Literal UI cần đưa vào resource |
|---|---|
| `Models/Authentication/SignInRequest.cs` | Validation username/password. |
| `Models/Authentication/SignUpRequest.cs` | Validation username/password/confirm password và quy tắc password. |
| `Models/Chapter/CreateChapterRequest.cs` | Validation series, title và content. |
| `Models/Chapter/UpdateChapterRequest.cs` | Validation title và content. |
| `Models/Genre/CreateGenreRequest.cs` | Validation name/description. |
| `Models/Genre/UpdateGenreRequest.cs` | Validation name/description. |
| `Models/Series/CreateSeriesRequest.cs` | Validation author, title, description và cover URL. |
| `Models/Series/UpdateSeriesRequest.cs` | Validation title, description và cover URL. |
| `Models/Series/SeriesResponse.cs` | `StatusLabel`: Hoàn thành/Đang tiến hành/Chưa xác định. |
| `Models/User/UserViewModel.cs` | Validation username, role, password và confirm password. |
| `Services/Authentication/AuthenticationService.cs` | Lỗi session thiếu user ID/role. |
| `Services/Common/ApiClient.cs` | Timeout, JSON lỗi, yêu cầu đăng nhập, network/server error và toàn bộ mapping HTTP 400/401/403/404/409. |
| `wwwroot/js/api-client.js` | `Đang kiểm tra…`, `Không sẵn sàng`, text link Swagger. |
| `App.razor` | `lang="vi"` hiện cố định; phải phản ánh văn hóa được chọn. |

## Định dạng theo culture

Không phải literal để dịch, nhưng phải sửa cùng đợt i18n. Những vị trí dưới đây đang ép định dạng Việt Nam hoặc số cố định:

- `Components/Shared/CommentSection.razor`
- `Components/Shared/Series/AuthorSeriesCard.razor`
- `Components/Shared/Series/SeriesCard.razor`
- `Components/Shared/Series/SeriesCommunityPanel.razor`
- `Components/Pages/Admin/Genres/Index.razor`
- `Components/Pages/Admin/Reports.razor`
- `Components/Pages/Admin/Users/Detail.razor`
- `Components/Pages/Admin/Users/Index.razor`
- `Components/Pages/Chapter/Read.razor`
- `Components/Pages/Series/Detail.razor`
- `Components/Pages/Studio/Series/Detail.razor`

Các format bị ảnh hưởng gồm `dd/MM/yyyy`, `dd/MM/yyyy HH:mm`, `N0`, `0.0` và các template thời gian tương đối (`Vừa xong`, `Hôm qua`, `x giờ trước`, …). Khi triển khai cần dùng `CultureInfo.CurrentCulture` và key có plural/parameter thay vì ghép chuỗi.

## Không phải text resource

Các mục sau phải giữ nguyên hoặc tách rõ label hiển thị với giá trị kỹ thuật:

- URL, route, API path, query key, DOM id, CSS class, key `localStorage`, tên JavaScript interop.
- Contract/enum gửi API: `Admin`, `Author`, `Censor`, `Reader`, `Pending`, `Resolved`, `Dismissed`, `series`, `chapters`. Chỉ label hiển thị của chúng được dịch.
- Nội dung do người dùng hoặc API cung cấp: tên/giới thiệu truyện, tên thể loại, chapter title/content, comment, username, ID và `response.ErrorMessage` từ backend.
- Brand `JoyleeBook` và các endpoint/service name kỹ thuật. Cần thống nhất với Product Owner nếu muốn dịch tên riêng như `Author Studio`; không thay đổi mặc định trong đợt này.

## Rủi ro cần xử lý trong thiết kế

1. `response.ErrorMessage`/`ProblemDetails.detail` từ API hiện được hiển thị nguyên văn. Một frontend English vẫn có thể nhận lỗi tiếng Việt từ backend. Cần chuẩn hóa error code ở API hoặc dùng fallback text theo HTTP status trên frontend; không dịch chuỗi backend bằng cách đoán nội dung.
2. Data Annotations đang dùng `ErrorMessage` literal. Không thể chỉ inject localizer vào component; cần chuyển sang `ErrorMessageResourceType`/`ErrorMessageResourceName` (hoặc validation service) để validation đổi theo culture lúc chạy.
3. Culture lưu chỉ ở `localStorage` sẽ làm SSR render tiếng Việt rồi đổi sau hydration. Dùng cookie culture của ASP.NET Core giúp SSR, reload, `PageTitle`, date/number và `html[lang]` cùng một nguồn sự thật.
4. Text tham số từ shared component chỉ được localize tại một nơi khi component thật sự sở hữu wording mặc định. Với text do trang cha quyết định, trang cha truyền `Localizer[...]` để không làm component nhận key mơ hồ.

## Thiết kế đã triển khai

Dùng `RequestLocalization` của ASP.NET Core cùng catalog JSON trung tâm, theo yêu cầu chỉ có một file lưu bản dịch:

1. Đăng ký `AddLocalization`, `RequestLocalizationOptions` cho `vi` và `en`; mặc định `vi`.
2. `Resources/Translations/**/*.json` (tách theo khu vực tính năng, mỗi file chứa hai nhóm `vi` và `en`), key dạng `Account.Login.Title`, `Common.Retry`, `Validation.Username.Required`. `JsonTranslationCatalog` là điểm đọc duy nhất của Frontend.
3. Thêm endpoint đổi culture chỉ ghi cookie an toàn cùng origin rồi reload URL hiện tại. Đặt toggle `VI | EN` ở `Header`, `AuthorStudioLayout` và `AdminLayout`; bảo đảm có label/tooltip đã localize.
4. Inject `IAppLocalizer` vào Razor; chuyển `PageTitle`, ARIA, dialog/snackbar, enum label và relative time sang key có tham số. Data Annotation dùng `ValidationMessages` để đọc cùng catalog theo culture hiện hành.
5. Đổi format date/number theo `CurrentCulture`, đổi `App.razor` sang `lang` theo current culture và chuyển Data Annotations sang resource-backed validation.
6. Cập nhật `api-client.js` để nhận text/culture từ DOM hoặc thay phần health này bằng Razor/JS interop; không để JavaScript giữ bản dịch riêng bị lệch resource set.

## Kiểm chứng sau khi triển khai

- Build Frontend và solution.
- Browser: đổi `VI → EN → VI`, reload URL sâu, mở tab mới; xác nhận cookie được giữ và không có nháy tiếng Việt khi chọn English.
- Kiểm tra tối thiểu: header, login/register validation, public Series/detail/reader, comment/report/rating, Author Studio, Admin Users/Genres/Reports, health page.
- Kiểm tra `PageTitle`, `html[lang]`, tooltip/ARIA bằng keyboard và date/number ở cả hai culture.
- Kiểm tra lỗi API trả về: fallback theo status được dịch, còn backend-provided text được nhận diện là phụ thuộc hợp đồng API.
