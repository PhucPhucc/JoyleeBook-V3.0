# JoyleeBook Web

## Bối cảnh sản phẩm

- Nền tảng web đọc, khám phá, viết và thảo luận truyện.
- User story hiện tại phục vụ người đọc cần đăng nhập để truy cập tài khoản và các tính năng cá nhân hóa.
- Frontend là Blazor Web App chạy Interactive Server, sử dụng MudBlazor và chỉ giao tiếp với backend qua YARP gateway.

## Cam kết trải nghiệm

- Ngôn ngữ giao diện: tiếng Việt; giữ nguyên tên API, route và field kỹ thuật.
- Phong cách hình ảnh: **Warm Editorial** theo `../JoyleeBook.Web.Shared/Design-System.md` — nền giấy ấm, mực đậm, plum làm màu thương hiệu, amber làm điểm nhấn.
- Nội dung và khả năng đọc được ưu tiên hơn trang trí; chuyển động nhẹ và có hỗ trợ `prefers-reduced-motion`.
- Form luôn có label, trạng thái focus rõ, vùng bấm tối thiểu 44px và thông báo lỗi gần nơi người dùng thao tác.

## Hợp đồng kỹ thuật cho xác thực

- Đăng nhập bằng `username` và `password` qua `POST /api/auth/sign-in`.
- JWT chỉ được lưu cho phiên trình duyệt hiện tại; frontend không lưu hoặc truy cập database.
- Đăng xuất qua `POST /api/auth/sign-out` với Bearer token hiện tại. Khi backend trả `204` hoặc token đã không còn hợp lệ (`401`), frontend xóa phiên cục bộ.
- Lỗi xác thực giữ lại username, không hiển thị chi tiết nội bộ; lỗi mạng cho phép thử lại.

## Nguồn quyết định

- `README.md`
- `../../docs/Architecture.md`
- `../JoyleeBook.Web.Shared/Design-System.md`
