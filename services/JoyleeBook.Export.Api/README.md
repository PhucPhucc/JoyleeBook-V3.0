# JoyleeBook Export API

Xuất một bộ truyện đã xuất bản ra PDF hoặc EPUB. Service không có database: lấy metadata từ Series và nội dung chương từ Chapters qua HTTP, dựng file trong bộ nhớ rồi trả về.

## Hợp đồng

`POST /api/export/series/{seriesId}` — qua Gateway, cần đăng nhập (policy `authenticated`).

```json
{ "format": "pdf", "chapterIds": null }
```

- `format`: `pdf` hoặc `epub`.
- `chapterIds`: danh sách id chương; `null`/rỗng = mọi chương đã xuất bản. Tối đa 300 chương mỗi lần (`Export:MaxChapters`).
- Chỉ chương `Published` của truyện đã xuất bản được xuất; không xuất chương nháp.

| Mã | Ý nghĩa | `errorCode` |
|---|---|---|
| 200 | `application/pdf` hoặc `application/epub+zip`, `Content-Disposition: attachment; filename="<slug>.pdf\|epub"` | |
| 400 | Định dạng sai; quá 300 chương; "tất cả" nhưng truyện có hơn 300 chương đã xuất bản | `Export.InvalidFormat`, `Export.TooManyChapters`, `Export.EmptySelection` |
| 401 | Thiếu token (Gateway) hoặc thiếu `X-Gateway-Key` (gọi thẳng) | |
| 404 | Truyện không tồn tại/chưa xuất bản; không chương nào khớp | `Export.SeriesNotFound`, `Export.NoPublishedChapters` |
| 422 | Một số `chapterIds` không thuộc truyện hoặc chưa xuất bản | `Export.ChaptersNotInSeries` |
| 503 | Series hoặc Chapters không phản hồi | `Export.SeriesUnavailable`, `Export.ChaptersUnavailable` |

`GET /api/export/health` công khai; `/health/live` và `/health/ready` không phụ thuộc dịch vụ nào.

## Luồng

1. `GET api/series/{id}` tới Series, gọi ẩn danh nên truyện chưa xuất bản trả 404.
2. `POST internal/chapters/export-content` tới Chapters: nội dung các chương đã xuất bản theo thứ tự `SortOrder`.
3. Tải ảnh bìa từ `CoverImageUrl` (http/https, 5 giây, 5 MB, JPEG/PNG; lỗi thì bỏ bìa).
4. `HtmlContentConverter` (AngleSharp) chuyển HTML đã sanitize (hoặc plain text seed) thành block trung gian.
5. `PdfBookBuilder` (QuestPDF, Community license, font Noto Serif nhúng) hoặc `EpubBookBuilder` (EPUB 3 bằng `ZipArchive` + `XmlWriter`).

## Cấu hình

- `GatewayTrust:Key` (bắt buộc, trùng Gateway) qua `appsettings.Local.json` (ignored, xem `appsettings.Local.example.json`) hoặc `GatewayTrust__Key`.
- `Series:BaseUrl`, `Chapters:BaseUrl` (local `http://localhost:5107/`, `http://localhost:5103/`; Compose `http://series:8080/`, `http://chapters:8080/`).
- `Export:MaxChapters`, `Export:CoverMaxBytes`, `Export:CoverTimeoutSeconds`, `Export:CoverAllowedHosts` (rỗng = mọi host; nên giới hạn về host Cloudinary khi deploy).

Cổng local 5110; container 8080. Dockerfile cài `libfontconfig1` cho SkiaSharp của QuestPDF.

## Hạn chế

- File không ghi tên tác giả: Series chỉ lưu `AuthorId`, chưa có endpoint public tra tên.
- Endpoint nội bộ của Chapters chưa xác minh `X-Gateway-Key` (giống phần còn lại của Chapters); chỉ an toàn trong mạng Compose.
- Mỗi lần xuất giữ toàn bộ file trong bộ nhớ (Export và Blazor Server); chưa có rate limit riêng.
