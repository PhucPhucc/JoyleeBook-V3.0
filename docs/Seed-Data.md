# Seed data

Dữ liệu mẫu để demo, tự thêm khi các API khởi động với `ASPNETCORE_ENVIRONMENT=Development` (`docker compose up`, `dotnet run` hoặc IDE). Môi trường khác không seed.

Seed chỉ thêm bản ghi còn thiếu theo ID cố định (hoặc cặp user/series), không ghi đè dữ liệu đã sửa. Muốn đổi dữ liệu mẫu thì sửa seeder **và** cập nhật file này.

| Service | Seeder | Dữ liệu |
|---|---|---|
| Authentication | `Data/Seeders/DemoDataSeeder.cs` | Tài khoản |
| Series | `Data/SeriesDataSeeder.cs` | Thể loại, Series |
| Chapters | `Data/ChapterDataSeeder.cs` | Chương |
| Library | `Data/LibraryDataSeeder.cs` | Lịch sử/tiến độ đọc (lấy chapter qua HTTP Chapters API) |
| Community | `Data/RatingDataSeeder.cs` | Đánh giá sao |
| Notification | `Data/NotificationDataSeeder.cs` | Thông báo |

## Tài khoản

Mật khẩu chung: **`DemoPassword123@`**. ID có dạng `d0000000-0000-4000-8000-0000000000NN`.

| NN | Username | Role | Email | Ghi chú |
|---|---|---|---|---|
| 01 | `demo.reader` | Reader | reader@joyleebook.local | Có nhiều lịch sử đọc nhất |
| 02 | `demo.author` | Author | author@joyleebook.local | 3 Series |
| 03 | `demo.admin` | Admin | admin@joyleebook.local | |
| 06 | `demo.censor` | Censor | censor@joyleebook.local | |
| 07 | `demo.author2` | Author | author2@joyleebook.local | 3 Series |
| 08 | `demo.author3` | Author | author3@joyleebook.local | 3 Series |
| 09 | `demo.author4` | Author | author4@joyleebook.local | 3 Series |
| 04 | `tktoan` | Reader | tktoan10a1@gmail.com | Tài khoản phụ của nhóm (email thật) |
| 05 | `toantk` | Reader | toantk.ce190173@gmail.com | Tài khoản phụ của nhóm (email thật) |

Nếu email đã được tài khoản khác dùng (vd đăng nhập Google), seeder để trống email của tài khoản demo. `ADMIN_USERNAME`/`ADMIN_PASSWORD` (nếu cấu hình) tạo thêm một admin riêng có ID ngẫu nhiên, không thuộc bộ dữ liệu này.

## Thể loại

Hệ thống cung cấp 25 thể loại mẫu (5 cơ bản + 20 thể loại bổ sung cho văn học mạng và tiểu thuyết).

| ID | Tên | Mô tả |
|---|---|---|
| `aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa` | Hành Động | Kịch tính, gay cấn, chiến đấu |
| `bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb` | Phiêu Lưu | Khám phá những vùng đất mới lạ |
| `cccccccc-cccc-cccc-cccc-cccccccccccc` | Lãng Mạn | Tình cảm lãng mạn, ngọt ngào |
| `dddddddd-dddd-dddd-dddd-dddddddddddd` | Hài Hước | Vui vẻ, hóm hỉnh, giải trí |
| `eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee` | Kỳ Ảo | Phép thuật, thế giới giả tưởng |
| `f0000000-0000-4000-8000-000000000001` | Tiên Hiệp | Tu chân luyện khí, cầu đạo trường sinh, nghịch thiên cải mệnh |
| `f0000000-0000-4000-8000-000000000002` | Kiếm Hiệp | Ân oán giang hồ, võ công tuyệt kỹ, hành hiệp trượng nghĩa |
| `f0000000-0000-4000-8000-000000000003` | Huyền Huyễn | Thế giới huyền bí, ma pháp, đấu khí và dị năng kỳ vĩ |
| `f0000000-0000-4000-8000-000000000004` | Khoa Huyễn | Khoa học viễn tưởng, công nghệ tương lai, du hành vũ trụ và AI |
| `f0000000-0000-4000-8000-000000000005` | Kinh Dị | Rùng rợn, giật gân, siêu nhiên huyền bí và tâm lý sợ hãi |
| `f0000000-0000-4000-8000-000000000006` | Trinh Thám | Phá án, suy luận logic, giải mã những bí ẩn và âm mưu ly kỳ |
| `f0000000-0000-4000-8000-000000000007` | Đô Thị | Cuộc sống hiện đại, thương trường, đời sống thị thành và lập nghiệp |
| `f0000000-0000-4000-8000-000000000008` | Lịch Sử | Bối cảnh dã sử, triều chính tranh quyền, tái hiện dòng chảy thời gian |
| `f0000000-0000-4000-8000-000000000009` | Quân Sự | Chiến thuật tác chiến, quân đội, vũ khí và chiến tranh quy mô |
| `f0000000-0000-4000-8000-000000000010` | Xuyên Không | Vượt qua thời không đến một thế giới, thời đại hoặc thân phận mới |
| `f0000000-0000-4000-8000-000000000011` | Trọng Sinh | Tái sinh làm lại cuộc đời cùng ký ức tiền kiếp, xoay chuyển vận mệnh |
| `f0000000-0000-4000-8000-000000000012` | Võng Du | Thế giới trò chơi thực tế ảo, cày cấp, săn boss và thi đấu eSports |
| `f0000000-0000-4000-8000-000000000013` | Hệ Thống | Sở hữu bảng trạng thái, nhận nhiệm vụ và phần thưởng tăng tiến |
| `f0000000-0000-4000-8000-000000000014` | Đồng Nhân | Sáng tác dựa trên thế giới, nhân vật từ tác phẩm gốc nổi tiếng |
| `f0000000-0000-4000-8000-000000000015` | Học Đường | Thanh xuân vườn trường, tình bạn, tình yêu tuổi học trò trong sáng |
| `f0000000-0000-4000-8000-000000000016` | Đời Thường | Những lát cắt cuộc sống bình dị, nhẹ nhàng, ấm áp và gần gũi |
| `f0000000-0000-4000-8000-000000000017` | Tâm Lý | Đào sâu vào nội tâm, xung đột cảm xúc và diễn biến tâm lý phức tạp |
| `f0000000-0000-4000-8000-000000000018` | Sinh Tồn | Vượt qua nghịch cảnh, thử thách sống còn trước tự nhiên và thảm họa |
| `f0000000-0000-4000-8000-000000000019` | Mạt Thế | Bối cảnh tận thế, virus, biến dị, quái vật và trật tự nhân loại mới |
| `f0000000-0000-4000-8000-000000000020` | Gia Đấu | Mưu lược gia tộc, tranh đoạt quyền lực chốn hào môn hoặc hậu trạch |

## Series và chương

Series mới có ID `e0000000-0000-4000-8000-0000000000NN`. Bản nháp (`IsPublish = false`) chỉ thấy trong Author Studio của chủ sở hữu; chương của bản nháp ở trạng thái Draft. Chương mới nhất của Series đã xuất bản được đăng hôm qua (hiện dấu "Mới").

| ID | Tên | Author | Trạng thái | Xuất bản | Thể loại | Chương | ⭐ TB |
|---|---|---|---|---|---|---|---|
| `11111111-…-111111111111` | Bí Mật Cổ Trấn Giữa Sương Mù | demo.author | Ongoing | ✅ | Hành Động, Phiêu Lưu | 25 | 4.6 (5) |
| `33333333-…-333333333333` | Hồi Ức Người Lữ Khách | demo.author | Completed | ✅ | Phiêu Lưu, Kỳ Ảo | 25 | 4.3 (3) |
| `e…01` | Những Lá Thư Chưa Gửi | demo.author | Ongoing | ❌ nháp | Lãng Mạn | 3 nháp | — |
| `e…02` | Kiếm Khách Phương Nam | demo.author2 | Ongoing | ✅ | Hành Động, Phiêu Lưu | 5 | 4.5 (4) |
| `e…03` | Tiệm Sách Cuối Con Đường | demo.author2 | Completed | ✅ | Lãng Mạn, Kỳ Ảo | 5 | 4.0 (3) |
| `e…04` | Học Viện Tinh Linh | demo.author2 | Ongoing | ❌ nháp | Kỳ Ảo | 3 nháp | — |
| `e…05` | Chuyến Tàu Qua Mùa Hạ | demo.author3 | Ongoing | ✅ | Lãng Mạn, Phiêu Lưu | 5 | 4.5 (4) |
| `e…06` | Nhật Ký Quán Cà Phê Mèo | demo.author3 | Completed | ✅ | Hài Hước | 5 | 3.7 (3) |
| `e…07` | Vương Quốc Dưới Lòng Biển | demo.author3 | Ongoing | ❌ nháp | Kỳ Ảo, Phiêu Lưu | 3 nháp | — |
| `e…08` | Thợ Săn Rồng Cuối Cùng | demo.author4 | Ongoing | ✅ | Kỳ Ảo, Hành Động | 5 | 4.5 (4) |
| `e…09` | Lớp Học Siêu Quậy | demo.author4 | Ongoing | ✅ | Hài Hước | 5 | 3.7 (3) |
| `e…10` | Bản Tình Ca Mùa Đông | demo.author4 | Ongoing | ❌ nháp | Lãng Mạn | 3 nháp | — |
| `e…11` -> `e…60` | 50 bộ truyện mở rộng (Đại Đạo Tranh Phong, Tuyệt Thế Vũ Thần...) | 4 authors xoay vòng | Ongoing / Completed | ✅ | Phủ 25 thể loại | 3 chương mỗi bộ | — |

⭐ TB: điểm trung bình (số lượt đánh giá). Tác giả không tự đánh giá truyện của mình.

## Lịch sử đọc (Library)

"Đang ở" là chương hiện tại và % cuộn; "Xong" là số chương đầu tiên được đánh dấu đã đọc xong. 100% nghĩa là đã đọc hết chương hiện tại.

| User | Series | Đang ở | Xong | Đọc lần cuối |
|---|---|---|---|---|
| demo.reader | Thợ Săn Rồng Cuối Cùng | Ch.1 – 15% | 0 | 10 phút trước |
| demo.reader | Bí Mật Cổ Trấn Giữa Sương Mù | Ch.3 – 42% | 2 | 15 phút trước |
| demo.reader | Hồi Ức Người Lữ Khách | Ch.5 – 100% | 5 | 15 phút trước |
| demo.reader | Kiếm Khách Phương Nam | Ch.4 – 60% | 3 | 30 phút trước |
| demo.reader | Chuyến Tàu Qua Mùa Hạ | Ch.2 – 25% | 1 | 1,5 giờ trước |
| demo.reader | Lớp Học Siêu Quậy | Ch.3 – 70% | 2 | 5 giờ trước |
| demo.reader | Tiệm Sách Cuối Con Đường | Ch.5 – 100% | 5 | 1 ngày trước |
| demo.reader | Nhật Ký Quán Cà Phê Mèo | Ch.5 – 100% | 5 | 2 ngày trước |
| demo.author | Bí Mật Cổ Trấn / Hồi Ức Người Lữ Khách | như demo.reader | | 15 phút trước |
| demo.author | Kiếm Khách Phương Nam | Ch.3 – 50% | 2 | 2 giờ trước |
| demo.author | Chuyến Tàu Qua Mùa Hạ | Ch.5 – 100% | 5 | 30 giờ trước |
| demo.author2 | Bí Mật Cổ Trấn Giữa Sương Mù | Ch.6 – 30% | 5 | 45 phút trước |
| demo.author2 | Thợ Săn Rồng Cuối Cùng | Ch.2 – 80% | 1 | 3 giờ trước |
| demo.author3 | Tiệm Sách Cuối Con Đường | Ch.4 – 40% | 3 | 20 phút trước |
| demo.author3 | Lớp Học Siêu Quậy | Ch.5 – 100% | 5 | 26 giờ trước |
| demo.author4 | Hồi Ức Người Lữ Khách | Ch.11 – 55% | 10 | 75 phút trước |
| demo.author4 | Nhật Ký Quán Cà Phê Mèo | Ch.3 – 35% | 2 | 8 giờ trước |
| demo.admin, tktoan, toantk | Bí Mật Cổ Trấn / Hồi Ức Người Lữ Khách | như demo.reader | | 15 phút trước |

## Đánh giá (Community)

| Series | Người đánh giá (số sao) |
|---|---|
| Bí Mật Cổ Trấn Giữa Sương Mù | demo.reader 5, tktoan 4, toantk 5, demo.author2 4, demo.author3 5 |
| Hồi Ức Người Lữ Khách | demo.reader 4, tktoan 5, demo.author4 4 |
| Kiếm Khách Phương Nam | demo.reader 5, demo.author 4, toantk 4, demo.author3 5 |
| Tiệm Sách Cuối Con Đường | demo.reader 5, tktoan 3, demo.author3 4 |
| Chuyến Tàu Qua Mùa Hạ | demo.reader 4, demo.author 5, toantk 5, demo.author4 4 |
| Nhật Ký Quán Cà Phê Mèo | demo.reader 3, tktoan 4, demo.author4 4 |
| Thợ Săn Rồng Cuối Cùng | demo.reader 5, tktoan 4, toantk 4, demo.author2 5 |
| Lớp Học Siêu Quậy | demo.reader 4, toantk 4, demo.author3 3 |

## Thông báo (Notification)

Mọi tài khoản có thông báo "Chào mừng đến JoyleeBook" (System, đã đọc). Thêm:

| User | Loại | Tiêu đề | Đã đọc |
|---|---|---|---|
| demo.reader | System | Chương mới: Kiếm Khách Phương Nam | ❌ |
| demo.reader | System | Chương mới: Thợ Săn Rồng Cuối Cùng | ❌ |
| tktoan | System | Chương mới: Bí Mật Cổ Trấn Giữa Sương Mù | ❌ |
| toantk | System | Chương mới: Chuyến Tàu Qua Mùa Hạ | ❌ |
| demo.admin | Moderation | Có báo cáo nội dung mới | ❌ |
| demo.censor | Moderation | Bình luận bị báo cáo | ❌ |
| demo.censor | Moderation | Đã xử lý báo cáo | ✅ |
| demo.author, demo.author2–4 | SubmissionStatus | Series đã được xuất bản (Series đầu tiên của mình) | ✅ |
| demo.author, demo.author2–4 | SubmissionStatus | Bản nháp chưa xuất bản (Series nháp của mình) | ❌ |

ID thông báo: `f0000000-0000-4000-8000-UUUUNNNNNNNN` (`UUUU` = số tài khoản, `NNNNNNNN` = thứ tự).

## Kịch bản demo gợi ý

1. `demo.reader`: trang chủ có "Đọc tiếp", lịch sử đọc, chuông thông báo có 2 chưa đọc.
2. `demo.author`: `/studio/series` có 2 truyện xuất bản + 1 bản nháp.
3. `demo.author2`–`4`: mỗi người 3 Series trong Studio, có lịch sử đọc truyện của tác giả khác.
4. `demo.admin` / `demo.censor`: trang Admin (`localhost:5082`) và thông báo kiểm duyệt.
