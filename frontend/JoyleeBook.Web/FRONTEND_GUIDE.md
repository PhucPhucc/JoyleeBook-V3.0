# Hướng Dẫn Lập Trình Frontend Blazor Server (JoyleeBook)

Tài liệu này cung cấp hướng dẫn từng bước để phát triển một tính năng (Feature) mới trên frontend Blazor Server của JoyleeBook, lấy ví dụ thực tế là tính năng **CRUD Series (ReadingBook)**.

---

## 1. Cấu trúc các lớp khi viết một Feature

Trong mô hình Blazor Server hiện tại, khi thêm một tính năng mới (ví dụ Quản lý Truyện - Series/ReadingBook), bạn cần làm việc ở 3 tầng chính:

1. **Models (DTOs)**: Nằm ở `Models/`. Định nghĩa cấu trúc dữ liệu Gửi (Request) và Nhận (Response) từ Backend/Gateway.
2. **Services**: Nằm ở `Services/`. Chứa logic gọi API (thông qua `HttpClient`) và xử lý nghiệp vụ trước khi đưa ra UI.
3. **Components (Pages & Shared)**: Nằm ở `Components/`. Giao diện người dùng. Nơi hiển thị dữ liệu và tiếp nhận sự kiện (click, submit,...).

---

## 2. Ví dụ thực tế: Dựng màn hình Quản lý Series (ReadingBook)

### Bước 1: Khai báo Models
*Đường dẫn: `Models/ReadingBook/`*

Khai báo các class ánh xạ chính xác với dữ liệu mà Backend API trả về/yêu cầu.

**`ReadingBookResponse.cs`** (Dữ liệu hiển thị)
```csharp
namespace JoyleeBook.Web.Models.ReadingBook;

public class ReadingBookResponse
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string CoverImageUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
```

**`CreateReadingBookRequest.cs`** (Dữ liệu tạo mới kèm Validation)
```csharp
using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Models.ReadingBook;

public class CreateReadingBookRequest
{
    [Required(ErrorMessage = "Tên truyện không được để trống")]
    [MaxLength(200, ErrorMessage = "Tên truyện quá dài")]
    public string Title { get; set; } = string.Empty;
    
    public string Description { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Tên tác giả không được để trống")]
    public string Author { get; set; } = string.Empty;
}
```

### Bước 2: Viết Service gọi API
*Đường dẫn: `Services/ReadingBookService.cs`*

Service này sẽ được nhúng (Inject) vào UI thông qua Dependency Injection đã được cài đặt tại `Program.cs`.

```csharp
using System.Net.Http.Json;
using JoyleeBook.Web.Models.ReadingBook;

namespace JoyleeBook.Web.Services;

public class ReadingBookService
{
    private readonly HttpClient _httpClient;
    
    // Cần cấu hình BaseAddress của HttpClient trong Program.cs để trỏ tới Gateway (ví dụ: http://localhost:5081)
    public ReadingBookService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<ReadingBookResponse>> GetAllAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<ReadingBookResponse>>("/api/series") 
               ?? new List<ReadingBookResponse>();
    }

    public async Task<ReadingBookResponse?> GetByIdAsync(int id)
    {
        return await _httpClient.GetFromJsonAsync<ReadingBookResponse>($"/api/series/{id}");
    }

    public async Task<bool> CreateAsync(CreateReadingBookRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/series", request);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var response = await _httpClient.DeleteAsync($"/api/series/{id}");
        return response.IsSuccessStatusCode;
    }
}
```

### Bước 3: Xây dựng UI Component (Pages)
*Đường dẫn: `Components/Pages/ReadingBook/`*

#### Màn hình danh sách (Index.razor)
```razor
@page "/readingbooks"
@inject ReadingBookService SeriesService
@using JoyleeBook.Web.Models.ReadingBook

<h3>Danh sách Truyện (Series)</h3>

<a href="/readingbooks/create" class="btn btn-primary mb-3">Thêm Truyện Mới</a>

@if (books == null)
{
    <p><em>Đang tải dữ liệu...</em></p>
}
else if (!books.Any())
{
    <p>Chưa có truyện nào trong cơ sở dữ liệu.</p>
}
else
{
    <table class="table">
        <thead>
            <tr>
                <th>ID</th>
                <th>Tên truyện</th>
                <th>Tác giả</th>
                <th>Thao tác</th>
            </tr>
        </thead>
        <tbody>
            @foreach (var book in books)
            {
                <tr>
                    <td>@book.Id</td>
                    <td>@book.Title</td>
                    <td>@book.Author</td>
                    <td>
                        <a href="/readingbooks/@book.Id" class="btn btn-info btn-sm">Xem</a>
                        <a href="/readingbooks/edit/@book.Id" class="btn btn-warning btn-sm">Sửa</a>
                        <button class="btn btn-danger btn-sm" @onclick="() => DeleteBook(book.Id)">Xóa</button>
                    </td>
                </tr>
            }
        </tbody>
    </table>
}

@code {
    private List<ReadingBookResponse>? books;

    // Hàm vòng đời: Chạy khi component được render lần đầu tiên
    protected override async Task OnInitializedAsync()
    {
        await LoadData();
    }

    private async Task LoadData()
    {
        books = await SeriesService.GetAllAsync();
    }

    private async Task DeleteBook(int id)
    {
        // Thực tế có thể dùng thư viện để bật Dialog xác nhận trước khi xóa
        var success = await SeriesService.DeleteAsync(id);
        if (success)
        {
            await LoadData(); // Refresh UI
        }
    }
}
```

#### Màn hình tạo mới (Create.razor)
```razor
@page "/readingbooks/create"
@inject ReadingBookService SeriesService
@inject NavigationManager Navigation
@using JoyleeBook.Web.Models.ReadingBook

<h3>Thêm Truyện Mới</h3>

<EditForm Model="request" OnValidSubmit="HandleSubmit">
    <!-- Component kích hoạt Validation dựa trên các DataAnnotations ở Model -->
    <DataAnnotationsValidator />
    <ValidationSummary class="text-danger" />

    <div class="mb-3">
        <label>Tên truyện:</label>
        <InputText @bind-Value="request.Title" class="form-control" />
    </div>
    <div class="mb-3">
        <label>Tác giả:</label>
        <InputText @bind-Value="request.Author" class="form-control" />
    </div>
    <div class="mb-3">
        <label>Mô tả:</label>
        <InputTextArea @bind-Value="request.Description" class="form-control" />
    </div>

    <button type="submit" class="btn btn-success">Lưu lại</button>
    <a href="/readingbooks" class="btn btn-secondary">Hủy</a>
</EditForm>

@code {
    private CreateReadingBookRequest request = new();

    private async Task HandleSubmit()
    {
        var success = await SeriesService.CreateAsync(request);
        if (success)
        {
            // Quay về trang danh sách sau khi thêm thành công
            Navigation.NavigateTo("/readingbooks");
        }
    }
}
```

---

## 3. Gợi ý thư viện UI (UI Component Libraries) cho Blazor

Thay vì dùng Bootstrap thuần hoặc viết CSS thủ công cho từng Form/Bảng, tôi đặc biệt khuyên bạn nên tích hợp một thư viện UI chuyên biệt cho Blazor. Điều này giúp đẩy nhanh tốc độ code và chuẩn hóa giao diện vô cùng tuyệt vời.

### 1. **MudBlazor** (⭐ Đề xuất dùng cho JoyleeBook)
- **Đặc điểm**: Dựa trên Material Design. Đây là thư viện Blazor phổ biến nhất hiện tại. Các control thiết kế cực đẹp, mượt mà và thân thiện với ứng dụng di động lẫn web.
- **Lý do chọn**: Code 100% bằng C#, không lệ thuộc JS/CSS bên ngoài. Rất phù hợp cho một ứng dụng đọc truyện hiện đại, dễ dàng làm dark-mode, hiển thị dạng thẻ (Cards) cho truyện.
- **Tích hợp**: `dotnet add package MudBlazor` (Sau đó cấu hình trong `_Imports.razor` và `Program.cs`)
- **Website**: https://mudblazor.com/

### 2. **Radzen Blazor Components**
- **Đặc điểm**: Gồm hơn 90 component phong phú. Có component `RadzenDataGrid` cực kỳ mạnh, hỗ trợ lọc, gom nhóm, xuất PDF/Excel sẵn.
- **Lý do chọn**: Tuyệt vời nhất khi bạn làm màn hình **Admin/CMS** (Quản lý chương, Quản lý tài khoản) vì tốc độ xây dựng bảng dữ liệu rất nhanh.
- **Website**: https://blazor.radzen.com/

### 3. **Blazorise**
- **Đặc điểm**: Hoạt động như một lớp trừu tượng (abstraction) trên các CSS Framework nổi tiếng. Bạn code logic một lần nhưng có thể đổi giao diện sang Bootstrap, Tailwind, Bulma, AntDesign tuỳ ý.
- **Lý do chọn**: Dễ thay đổi framework CSS về sau nếu dự án đổi ý thiết kế.
- **Website**: https://blazorise.com/

### 4. **Ant Design Blazor**
- **Đặc điểm**: Bê nguyên hệ thống thiết kế Ant Design (rất nổi tiếng trong ReactJS/VueJS) vào Blazor.
- **Lý do chọn**: Phù hợp cho các dashboard quản trị nghiệp vụ phức tạp, phong cách Enterprise chuẩn mực.
- **Website**: https://antblazor.com/

> **Kết luận tư vấn:** Đối với màn hình End-User (người đọc truyện), hãy dùng **MudBlazor** để đạt hiệu ứng UI bóng bẩy, nhẹ nhàng, có sẵn Dark mode. Đối với trang Admin (Quản trị viên), **Radzen** là lựa chọn tuyệt vời để làm bảng dữ liệu.

---

## 4. Quy tắc Lập trình (Coding Conventions) & Shared Components

Để đảm bảo source code của team được đồng nhất, hãy tuân thủ các quy tắc sau:

### 4.1. Sử dụng `.editorconfig`
Dự án đã được cấu hình `.editorconfig` ở thư mục gốc để chuẩn hóa format code (4 spaces, C# conventions).
- Nếu dùng **Visual Studio 2022**, IDE sẽ tự động áp dụng.
- Nếu dùng **VS Code**, hãy cài đặt extension `EditorConfig for VS Code` và `C# Dev Kit` (đã được cấu hình trong `.vscode/extensions.json`).

### 4.2. Các Components Dùng Chung (Joylee Components)
Thay vì sử dụng trực tiếp các components gốc của MudBlazor ở khắp mọi nơi, **bắt buộc** dùng các components vỏ bọc (wrapper) đã được team định nghĩa sẵn trong `Components/Shared` để đảm bảo UI đồng nhất (spacing, màu sắc, template dữ liệu trống):

- **`JoyleeDataGrid.razor`**: Dùng để hiển thị bảng dữ liệu (thay cho `MudDataGrid`). Đã tích hợp sẵn phân trang, tìm kiếm và form báo "Không có dữ liệu".
- **`JoyleeDialog.razor`**: Dùng cho các popup Modal (xác nhận xóa, xem chi tiết).
- **`JoyleePageHeader.razor`**: Bắt buộc dùng ở trên cùng của mỗi trang quản trị để hiển thị Tiêu đề và các nút thao tác chung.

*(Xem code các file này trong `Components/Shared/` để biết các Parameters có thể truyền vào).*
