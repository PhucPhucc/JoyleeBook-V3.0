# Joyleebook Design System v1.0

> Design system đa nền tảng cho website Blazor/ASP.NET và ứng dụng Flutter.
>
> Hướng hình ảnh: **Warm Editorial** — ấm, tập trung vào việc đọc lâu, hiện đại nhưng không lạnh lẽo.

Stitch AI: https://stitch.withgoogle.com/projects/18202587658350678725

## 1. Product foundation

### Tầm nhìn

Joyleebook là nền tảng đọc, viết và thảo luận truyện chữ. Giao diện cần phục vụ đồng thời ba bối cảnh:

1. **Đọc và khám phá:** nhẹ, yên tĩnh, ưu tiên nội dung.
2. **Sáng tác và quản lý:** rõ ràng, hiệu quả, có trạng thái xuất bản.
3. **Quản trị hệ thống:** nhiều dữ liệu nhưng vẫn cùng ngôn ngữ hình ảnh.

### Nguyên tắc thiết kế

- **Content first:** bìa, tiêu đề, tác giả và nội dung chương luôn có thứ bậc rõ nhất.
- **Calm by default:** hạn chế màu mạnh, bóng đổ và card lồng card; dành màu brand cho hành động chính.
- **Readable for hours:** typography đọc truyện tách khỏi typography UI; chiều rộng dòng và line-height có giới hạn.
- **Progressive disclosure:** chức năng nâng cao của tác giả/admin chỉ xuất hiện khi đúng ngữ cảnh.
- **Cross-platform semantics:** web và mobile dùng cùng tên token, component state và ý nghĩa hành động.
- **Accessible without exception:** thao tác bàn phím, focus ring, contrast và touch target là yêu cầu nền tảng.

## 2. Brand direction

### Tính cách

- Ấm áp, trí tưởng tượng, đáng tin cậy.
- Có chất biên tập sách nhưng không mô phỏng sách giấy quá mức.
- Trang đọc tối giản; khu vực khám phá có nhiều hình ảnh và nhịp điệu hơn.

### Logo direction

Wordmark **Joyleebook** dùng chữ sans đậm, mềm. Biểu tượng gợi ý là một cuốn sách mở kết hợp tia sáng nhỏ hoặc dấu trang. Không dùng biểu tượng quá chi tiết ở kích thước 20–24 px.

### Màu thương hiệu

- **Plum** là màu nhận diện và hành động chính.
- **Amber** tạo điểm nhấn vui vẻ, dùng cho highlight, thành tích và focus.
- **Paper/Ink** thay thế trắng–đen thuần trong phần lớn bề mặt để giảm chói.

## 3. Design tokens

### 3.1 Primitive colors

| Family | Token | Hex | Mục đích |
|---|---|---:|---|
| Paper | `paper/0` | `#FFFFFF` | Bề mặt sáng nhất |
| Paper | `paper/50` | `#FFFCF7` | Canvas light |
| Paper | `paper/100` | `#FBF5EC` | Surface subtle |
| Paper | `paper/200` | `#F3E8D8` | Hover/selected nhẹ |
| Paper | `paper/300` | `#E8D7C2` | Border ấm |
| Ink | `ink/100` | `#F2ECE8` | Chữ sáng trên dark |
| Ink | `ink/200` | `#E2D9D2` | Border light |
| Ink | `ink/300` | `#C9BDB3` | Secondary text dark |
| Ink | `ink/400` | `#AA9A8F` | Muted text dark |
| Ink | `ink/500` | `#8A7A70` | Muted text light |
| Ink | `ink/600` | `#6D5E56` | Strong border dark |
| Ink | `ink/700` | `#574A43` | Secondary text light |
| Ink | `ink/800` | `#3A312D` | Dark subtle surface |
| Ink | `ink/900` | `#2A2421` | Dark surface |
| Ink | `ink/950` | `#1D1917` | Dark canvas / primary text |
| Plum | `plum/50` | `#F8F2FA` | Brand subtle light |
| Plum | `plum/100` | `#F0E2F4` | Selected light |
| Plum | `plum/200` | `#DFC3E7` | Decorative |
| Plum | `plum/300` | `#C89AD5` | Focus / dark accent |
| Plum | `plum/400` | `#AD72BF` | Dark theme accent |
| Plum | `plum/500` | `#914FA7` | Brand dark |
| Plum | `plum/600` | `#773B8E` | Brand light |
| Plum | `plum/700` | `#5F2E72` | Brand hover light |
| Plum | `plum/800` | `#492258` | Strong brand |
| Plum | `plum/900` | `#34183F` | Brand subtle dark |
| Amber | `amber/50` | `#FFF8E8` | Accent subtle light |
| Amber | `amber/100` | `#FCEBC2` | Highlight |
| Amber | `amber/200` | `#F8D88F` | Dark warning text |
| Amber | `amber/300` | `#F0BD5A` | Accent dark |
| Amber | `amber/400` | `#E5A039` | Accent hover |
| Amber | `amber/500` | `#D58522` | Accent light |
| Amber | `amber/600` | `#B76917` | Strong accent |
| Amber | `amber/700` | `#8F4E13` | Warning / dark fill |
| Status | `green/50` | `#EDF8F2` | Success subtle |
| Status | `green/600` | `#2D7B57` | Success strong |
| Status | `red/50` | `#FFF0EE` | Danger subtle |
| Status | `red/600` | `#B74B43` | Danger strong |
| Status | `blue/50` | `#EEF6FF` | Info subtle |
| Status | `blue/600` | `#3976B8` | Info strong |
| Overlay | `black/48` | `rgba(0,0,0,.48)` | Scrim/modal |

### 3.2 Semantic colors

Figma Starter chỉ hỗ trợ một mode cho mỗi collection. Vì vậy Joyleebook dùng hai collection song song: `Color · Light` và `Color · Dark`. Tên variable và code syntax trong hai collection giống nhau.

| Semantic token | Light | Dark | Vai trò |
|---|---:|---:|---|
| `color/bg/canvas` | `#FFFCF7` | `#1D1917` | Nền ứng dụng |
| `color/bg/surface` | `#FFFFFF` | `#2A2421` | Card, panel, input |
| `color/bg/surface-subtle` | `#FBF5EC` | `#3A312D` | Vùng phụ |
| `color/bg/surface-raised` | `#FFFFFF` | `#3A312D` | Popover, elevated panel |
| `color/bg/brand` | `#773B8E` | `#914FA7` | Primary action |
| `color/bg/brand-hover` | `#5F2E72` | `#773B8E` | Hover/pressed |
| `color/bg/brand-subtle` | `#F8F2FA` | `#34183F` | Selected/brand tint |
| `color/bg/accent` | `#D58522` | `#F0BD5A` | Highlight/action phụ |
| `color/bg/accent-subtle` | `#FFF8E8` | `#8F4E13` | Highlight area |
| `color/bg/success` | `#EDF8F2` | `#2D7B57` | Published/success |
| `color/bg/warning` | `#FFF8E8` | `#8F4E13` | Draft/attention |
| `color/bg/danger` | `#FFF0EE` | `#B74B43` | Error/destructive |
| `color/text/primary` | `#1D1917` | `#FFFCF7` | Tiêu đề, nội dung chính |
| `color/text/secondary` | `#574A43` | `#C9BDB3` | Metadata |
| `color/text/muted` | `#574A43` | `#AA9A8F` | Placeholder, chú thích |
| `color/text/disabled` | `#AA9A8F` | `#8A7A70` | Disabled |
| `color/text/on-brand` | `#FFFFFF` | `#FFFFFF` | Trên brand fill |
| `color/text/on-accent` | `#1D1917` | `#1D1917` | Trên amber fill |
| `color/text/brand` | `#5F2E72` | `#DFC3E7` | Brand text |
| `color/text/link` | `#773B8E` | `#C89AD5` | Link |
| `color/text/success` | `#2D7B57` | `#EDF8F2` | Success text |
| `color/text/warning` | `#8F4E13` | `#F8D88F` | Warning text |
| `color/text/danger` | `#B74B43` | `#FFF0EE` | Error text |
| `color/border/default` | `#E2D9D2` | `#574A43` | Border thường |
| `color/border/strong` | `#C9BDB3` | `#6D5E56` | Divider/strong border |
| `color/border/brand` | `#914FA7` | `#AD72BF` | Brand border |
| `color/border/focus` | `#914FA7` | `#F0BD5A` | Focus ring |
| `color/border/danger` | `#B74B43` | `#B74B43` | Error field |
| `color/icon/default` | `#574A43` | `#C9BDB3` | Icon thường |
| `color/icon/muted` | `#8A7A70` | `#AA9A8F` | Icon phụ |
| `color/icon/on-brand` | `#FFFFFF` | `#FFFFFF` | Icon trên brand |
| `color/icon/brand` | `#773B8E` | `#C89AD5` | Icon brand |
| `color/icon/success` | `#2D7B57` | `#EDF8F2` | Success icon |
| `color/icon/danger` | `#B74B43` | `#FFF0EE` | Danger icon |
| `color/overlay/scrim` | `rgba(0,0,0,.48)` | `rgba(0,0,0,.48)` | Modal/sheet scrim |

### 3.3 Spacing and dimensions

Base unit: **4 px**.

| Token | Value | Dùng cho |
|---|---:|---|
| `space/0` | 0 | Reset |
| `space/1` | 4 | Icon gap nhỏ |
| `space/2` | 8 | Inline spacing |
| `space/3` | 12 | Control content |
| `space/4` | 16 | Mobile padding |
| `space/5` | 20 | Card padding |
| `space/6` | 24 | Section gap nhỏ |
| `space/8` | 32 | Section gap |
| `space/10` | 40 | Hero/card group |
| `space/12` | 48 | Desktop section |
| `space/16` | 64 | Desktop page rhythm |

| Token | Value |
|---|---:|
| `radius/none` | 0 |
| `radius/sm` | 6 |
| `radius/md` | 10 |
| `radius/lg` | 16 |
| `radius/xl` | 24 |
| `radius/full` | 999 |
| `size/control/s` | 36 |
| `size/control/m` | 44 |
| `size/control/l` | 52 |
| `size/icon/s` | 16 |
| `size/icon/m` | 20 |
| `size/icon/l` | 24 |
| `size/touch/min` | 44 |
| `stroke/thin` | 1 |
| `stroke/strong` | 2 |
| `width/reader/compact` | 560 |
| `width/reader/comfortable` | 720 |

### 3.4 Typography

**Inter** dùng cho UI, navigation, form và dashboard. **Literata** dùng cho nội dung chương, trích dẫn và preview đọc.

| Text style | Font | Size / line-height | Use case |
|---|---|---:|---|
| `Display/Brand` | Inter Bold | 48 / 56 | Landing hero |
| `Heading/H1` | Inter Bold | 36 / 44 | Page title |
| `Heading/H2` | Inter Semi Bold | 28 / 36 | Section title |
| `Heading/H3` | Inter Semi Bold | 22 / 30 | Card group/dialog title |
| `Body/Large` | Inter Regular | 18 / 28 | Lead text |
| `Body/Medium` | Inter Regular | 16 / 24 | UI body |
| `Body/Small` | Inter Regular | 14 / 20 | Metadata/helper |
| `Label/Medium` | Inter Medium | 14 / 20 | Button, field label |
| `Caption` | Inter Medium | 12 / 16 | Badge, timestamp |
| `Reader/Mobile` | Literata Regular | 18 / 30 | Nội dung mobile |
| `Reader/Desktop` | Literata Regular | 20 / 34 | Nội dung desktop |
| `Reader/Emphasis` | Literata SemiBold | 20 / 34 | Nhấn mạnh |
| `Reader/Quote` | Literata Italic | 20 / 34 | Trích dẫn |

Quy tắc đọc:

- Desktop: 56–75 ký tự mỗi dòng, cột nội dung 560–720 px.
- Mobile: padding ngang 20 px, cỡ chữ mặc định 18 px, line-height 30 px.
- Khoảng cách đoạn: 0.75–1 lần line-height; không căn đều hai lề.
- Người dùng được đổi font size, line-height, width và theme nhưng không giảm dưới 16 px.

### 3.5 Elevation and motion

| Style | CSS equivalent | Use case |
|---|---|---|
| `Elevation/Sm` | `0 1px 2px rgba(29,25,23,.08)` | Story card hover |
| `Elevation/Md` | `0 8px 24px rgba(29,25,23,.12)` | Dropdown/popover |
| `Elevation/Lg` | `0 20px 48px rgba(29,25,23,.18)` | Modal/sheet |

Motion:

- Micro interaction: 120–160 ms, ease-out.
- Panel, sheet, dialog: 200–240 ms.
- Không animation cho nội dung văn bản khi chuyển chương.
- Tôn trọng `prefers-reduced-motion` trên web và reduce motion của hệ điều hành trên mobile.

## 4. Responsive system

### Breakpoints

| Name | Range | Behavior |
|---|---:|---|
| Mobile | `< 600` | 1 cột, bottom navigation, modal thành bottom sheet |
| Tablet | `600–1023` | 2 cột, navigation rail khi phù hợp |
| Desktop | `1024–1439` | Header/sidebar, content grid 12 cột |
| Wide | `≥ 1440` | Max content width 1280 px, không kéo giãn reader |

### Grid

- Mobile: 4 columns, margin 16 px, gutter 16 px.
- Tablet: 8 columns, margin 24 px, gutter 20 px.
- Desktop: 12 columns, margin 32–64 px, gutter 24 px.
- Reader không bám grid toàn trang; luôn dùng cột đọc độc lập 560–720 px.

## 5. Core component contracts

### 5.1 Button

- Variants: `Primary`, `Secondary`, `Ghost`, `Danger`.
- Sizes: `S=36`, `M=44`, `L=52`.
- States: `Default`, `Hover`, `Pressed`, `Focus`, `Disabled`, `Loading`.
- Properties: label text, leading icon, trailing icon, full-width.
- Mobile sử dụng tối thiểu 44 px; nút chính trong form mobile mặc định full-width.
- Mỗi màn hình chỉ có một hành động `Primary` nổi trội trong cùng vùng.

### 5.2 Icon Button / Toggle

- Visual size 20–24 px trong touch target tối thiểu 44 × 44 px.
- Variants: `Ghost`, `Subtle`, `Brand`.
- Toggle states cho bookmark, like/reaction, follow và theme.
- Luôn có tooltip trên web và semantic label trên Flutter.

### 5.3 Text Field / Search

- Anatomy: label, input, optional leading icon, optional trailing action, helper/error.
- States: default, hover, focus, filled, disabled, error.
- Control height 44 px; textarea min-height 120 px.
- Search có clear action, loading state và keyboard shortcut trên desktop.
- Không dùng placeholder thay cho label ở form đăng ký/đăng nhập/chỉnh sửa.

### 5.4 Chip / Badge

- `Filter Chip`: selectable; dùng cho genre và filter.
- `Status Badge`: non-interactive; `Draft`, `Published`, `Locked`, `Banned`, `New`.
- `Tag`: metadata ngắn; không dùng quá ba tag trên Story Card.
- Height 28–32 px, radius full.

### 5.5 Avatar

- Sizes: 24, 32, 40, 64, 96 px.
- Fallback initials trên nền brand-subtle.
- Có status ring cho creator/admin khi thật sự cần; không dùng decoration mặc định.

### 5.6 Story Card

- Variants: `Grid`, `List`, `Compact`.
- Cover ratio: **2:3**.
- Anatomy: cover, title tối đa 2 dòng, author, rating, genres, chapter count/update time, bookmark toggle.
- `Grid`: khám phá/home; `List`: search/history; `Compact`: sidebar/recommendation.
- Reading progress dùng progress bar 4 px và label chương gần nhất.
- Không đặt cả description dài, genres, rating và nhiều button cùng lúc trên card mobile.

### 5.7 Chapter Row

- Anatomy: chapter number/title, status, update time, optional lock icon, overflow menu.
- Author mode thêm drag handle, publish status và reorder affordance.
- Reader mode nhấn toàn hàng để mở chương; chapter đã đọc dùng text secondary.
- Locked chapter phải giải thích lý do khi người dùng tương tác.

### 5.8 Reader Toolbar

- Desktop: thanh sticky gọn ở top hoặc cạnh cột đọc.
- Mobile: top app bar tối giản; settings mở bottom sheet.
- Controls: previous/next chapter, chapter list, bookmark, theme, font size, line-height, content width.
- Auto-hide chỉ trên mobile khi cuộn xuống; xuất hiện lại khi cuộn lên hoặc chạm màn hình.
- Progress được lưu âm thầm; chỉ hiện toast khi lỗi đồng bộ.

### 5.9 Navigation

- Web reader: logo, Discover, Library, Write, Search, Notifications, Profile.
- Web author/admin: left sidebar; không nhồi chức năng quản trị vào header đọc truyện.
- Mobile bottom navigation: `Khám phá`, `Tìm kiếm`, `Thư viện`, `Cá nhân`; action `Viết` nằm ở profile/creator entry hoặc FAB có ngữ cảnh.
- Badge notification dùng số tối đa `99+`.

### 5.10 Feedback and status

- Toast: success/info không chặn; 4–6 giây.
- Dialog: xác nhận delete, unpublish, ban/unban.
- Bottom sheet: reader settings, mobile filters, chapter actions.
- Empty state: một minh họa đơn giản, title, mô tả, tối đa một CTA chính.
- Skeleton giữ đúng kích thước Story Card/Chapter Row để tránh layout shift.
- Report comment là flow riêng có reason, optional detail và confirmation.

### Extension components

Sau v1 nên bổ sung `Comment Item`, `Reaction Bar`, `Tabs`, `Pagination`, `Stat Card`, `Data Table`, `Dropdown`, `Checkbox`, `Switch`, `File/Cover Upload` và `Rich Text Chapter Editor`.

## 6. Information architecture

| Domain | Screens / flows |
|---|---|
| Authentication | Sign in, Sign up, Forgot/Reset password, Change password |
| Discovery | Home, Genres, Search results, Story detail |
| Reading | Chapter reader, Chapter list, Reading progress, History, Bookmarks |
| Profile/social | Profile, Edit profile, Stories, Comments, Followers, Following, Reading statistics |
| Author Studio | Dashboard, Create/Edit story, Chapter list, Chapter editor, Reorder, Publish/Unpublish, Lock/Unlock |
| Community | Chapter comments, Edit/Delete comment, Reactions, Report flow |
| Notifications | Notification list, unread filter, mark all seen |
| Admin | System statistics, Users, Create/Update/Delete/Ban user, Genres CRUD |

## 7. Reference screen set

Design system nên được kiểm chứng bằng các màn hình sau:

1. **Discover/Home — desktop:** hero nhỏ, continue reading, trending stories, genres.
2. **Search — desktop/mobile:** search field, filter chips, sort, Story Card list/grid.
3. **Story Detail — desktop/mobile:** cover, metadata, rating, bookmark, chapter list.
4. **Reader — desktop/mobile:** cột Literata, reader toolbar, progress và comment entry.
5. **Library — mobile:** reading list, bookmarks, history tabs.
6. **Profile — desktop/mobile:** profile header, stats, stories/comments/follow graph.
7. **Author Studio — desktop:** sidebar, stories table/cards, status và analytics.
8. **Chapter Editor — desktop:** title, editor, autosave state, publish action.
9. **Notifications — mobile:** grouped list, unread states.
10. **Admin Dashboard — desktop:** stat cards, chart placeholders, users/genres tables.

## 8. Feature behavior rules

- Publish/unpublish, delete, ban/unban là hành động có hậu quả; luôn xác nhận và mô tả tác động.
- Reorder chapter dùng drag-and-drop trên desktop, drag handle rõ ràng trên mobile; có nút save/cancel hoặc autosave status.
- Rating dùng thang 1–5; người dùng thấy rating của mình và có thể cập nhật.
- Follow/bookmark/reaction là optimistic UI, nhưng rollback và báo lỗi nếu API thất bại.
- Notification unread dùng cả dot + font weight, không chỉ màu.
- Progress đọc cập nhật theo chapter và vị trí; đồng bộ đa thiết bị nhưng không làm gián đoạn việc đọc.

## 9. Accessibility

- Contrast text thường tối thiểu 4.5:1; text lớn tối thiểu 3:1.
- Focus indicator tối thiểu 2 px và tương phản 3:1 với vùng xung quanh.
- Touch target tối thiểu 44 × 44 px.
- Không dùng màu làm tín hiệu trạng thái duy nhất; thêm icon/label.
- Reader hỗ trợ zoom, đổi font size, line-height, theme và reduced motion.
- Web có skip link, landmark đúng và thứ tự tab hợp lý.
- Flutter thêm `Semantics`, tooltip và label cho icon-only controls.
- Cover image có alt text dạng `Bìa truyện {title}`; decorative artwork dùng alt rỗng.

## 10. Code mapping

### Naming convention

| Layer | Figma | CSS / Blazor | Flutter |
|---|---|---|---|
| Semantic color | `color/bg/canvas` | `var(--jl-color-bg-canvas)` | `JoyleebookColors.bgCanvas` |
| Spacing | `space/4` | `var(--jl-space-4)` | `JoyleebookDim.space4` |
| Radius | `radius/md` | `var(--jl-radius-md)` | `JoyleebookDim.radiusMd` |
| Typography | `size/body/md` | `var(--jl-type-size-body-md)` | `JoyleebookType.sizeBodyMd` |

### Blazor theme strategy

```css
:root,
[data-theme="light"] {
  --jl-color-bg-canvas: #fffcf7;
  --jl-color-bg-surface: #ffffff;
  --jl-color-text-primary: #1d1917;
  --jl-color-text-secondary: #574a43;
  --jl-color-bg-brand: #773b8e;
  --jl-color-text-on-brand: #ffffff;
  --jl-color-border-default: #e2d9d2;
  --jl-color-border-focus: #914fa7;
}

[data-theme="dark"] {
  --jl-color-bg-canvas: #1d1917;
  --jl-color-bg-surface: #2a2421;
  --jl-color-text-primary: #fffcf7;
  --jl-color-text-secondary: #c9bdb3;
  --jl-color-bg-brand: #914fa7;
  --jl-color-text-on-brand: #ffffff;
  --jl-color-border-default: #574a43;
  --jl-color-border-focus: #f0bd5a;
}
```

- Theme được đặt bằng `data-theme` tại `html` hoặc root app.
- Blazor components chỉ dùng semantic variable, không tham chiếu primitive trực tiếp.
- State class thống nhất: `.is-hovered`, `.is-pressed`, `.is-selected`, `.is-disabled`, `.is-loading` khi state không thể biểu diễn bằng pseudo-class.

### Flutter theme strategy

- Tạo `JoyleebookColors extends ThemeExtension<JoyleebookColors>`.
- Có `JoyleebookColors.light` và `JoyleebookColors.dark` với cùng field names.
- Typography UI dùng `TextTheme` của Inter; reader dùng một `ReaderTextTheme` riêng với Literata.
- Component widget dùng semantic theme qua `Theme.of(context).extension<JoyleebookColors>()`.
- Không đặt hex trực tiếp trong widget nghiệp vụ.

## 11. Figma file architecture

```text
00 · Cover
01 · Getting Started
02 · Foundations · Color
03 · Foundations · Typography
04 · Foundations · Spacing & Elevation
---
10 · Component · Button
11 · Component · Icon Button
12 · Component · Text Field & Search
13 · Component · Chip & Badge
14 · Component · Avatar
15 · Pattern · Story Card
16 · Pattern · Chapter Row
17 · Pattern · Reader Toolbar
18 · Pattern · Navigation
19 · Pattern · Feedback & Status
---
20 · Reference · Reader
21 · Reference · Discovery
22 · Reference · Author Studio
23 · Reference · Admin
99 · Changelog
```

### Variable collections

1. `Primitives` — one mode `Value`.
2. `Color · Light` — one mode `Light`.
3. `Color · Dark` — one mode `Dark`.
4. `Dimension` — one mode `Value`.
5. `Typography` — one mode `Value`.

Khi nâng cấp Figma lên Professional, nên hợp nhất hai collection màu thành `Color` với hai mode `Light` và `Dark`, giữ nguyên variable names và code syntax.

## 12. Definition of done

- Tất cả component dùng Auto Layout và semantic variables.
- Component state/variant không vượt quá 30 combinations trong một set.
- Không có variable `ALL_SCOPES`, alias hỏng hoặc tên layer mặc định.
- Component có description, usage, do/don't và trạng thái disabled/loading/error khi liên quan.
- Mỗi foundation/component page được kiểm tra bằng metadata và screenshot.
- Reader desktop/mobile đạt width, type scale và contrast đã định nghĩa.
- Mapping CSS/Flutter có cùng ý nghĩa và naming ổn định.

## 13. Current Figma implementation status

Đã tạo trong file Figma:

- 5 variable collections.
- 40 primitive color variables.
- 28 dimension variables.
- 17 typography variables.

Cần tiếp tục từ `P1.c` khi Figma MCP Starter cho phép gọi lại:

- Tạo 35 semantic variables cho mỗi collection Light/Dark.
- Tạo text/effect styles.
- Tạo page skeleton, foundations documentation và components.
- Chạy accessibility, naming và unresolved-binding audit.

Continuation instruction:

> Continue Joyleebook design system build, run ID `joyleebook-v1`, Figma file key `BxDsY5EQNOBv19TCquqJqo`. Load `figma-use` and `figma-generate-library`, reconstruct file state, then resume from `P1.c` without duplicating existing tokens.


## 14. Áp dụng trên web MudBlazor

Web dùng `Theme/JoyleeTheme.cs` làm nguồn palette/typography; `tokens.css` ánh xạ semantic CSS sang biến palette MudBlazor và khai báo token riêng. Tham khảo [FRONTEND_GUIDE.md](FRONTEND_GUIDE.md) và hai trang Series đang triển khai.

- UI: Inter; Literata được khai báo cho nội dung reader tương lai. Breakpoint CSS sản phẩm 600/1024/1440, độc lập breakpoint có sẵn của MudBlazor.
- Theme Sáng/Tối/Hệ thống đồng bộ `data-theme` tại html với MudThemeProvider; preference lưu local trên trình duyệt.
- Muted text light dùng `#574A43` để đáp ứng 4.5:1; focus light dùng `#914FA7` để đáp ứng 3:1. Primitive cũ vẫn giữ để dùng cho trường hợp phù hợp như disabled/decorative.
- Trên web, muted dark alias text secondary `#C9BDB3`. Status nền nhẹ và màu hành động MudBlazor là hai vai trò riêng: status success dark dùng nền `#234333`/chữ `#B1E1C7`, warning/accent-subtle dùng `#49351F`/`#F8D88F`, danger dùng `#542C29`/`#F0A49D` để giữ chữ rõ trên badge.
- DoD web: build và test component thành công; kiểm tra browser light/dark, keyboard/focus, mobile, ảnh lỗi, loading/empty/error và dữ liệu thật qua gateway. Các quy tắc Auto Layout/variable collections ở phần Figma không phải kiểm chứng runtime web.
- Stitch Story Detail tham chiếu: screen `e236f699291141949fa852aa12a16553`, project `18202587658350678725`. Chỉ triển khai phần có dữ liệu Series; không thêm nội dung giả cho các service chưa tích hợp.
