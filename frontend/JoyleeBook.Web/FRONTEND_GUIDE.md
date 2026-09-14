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

### Bước 2: Khai báo Interface & Viết Service gọi API
*Đường dẫn: `Interfaces/IReadingBookService.cs` và `Services/ReadingBookService.cs`*

Tạo Interface để định nghĩa hợp đồng giao tiếp:
**`IReadingBookService.cs`**
```csharp
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.ReadingBook;

namespace JoyleeBook.Web.Interfaces;

public interface IReadingBookService
{
    Task<ApiResponse<List<ReadingBookResponse>>> GetAllAsync();
    Task<ApiResponse<ReadingBookResponse>> GetByIdAsync(int id);
    Task<ApiResponse<ReadingBookResponse>> CreateAsync(CreateReadingBookRequest request);
    Task<ApiResponse<bool>> DeleteAsync(int id);
}
```

Service này sử dụng `IApiClient` để tự động xử lý lỗi và map kết quả vào `ApiResponse`:
**`ReadingBookService.cs`**
```csharp
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.ReadingBook;
using JoyleeBook.Web.Services.Common;
using JoyleeBook.Web.Interfaces;

namespace JoyleeBook.Web.Services;

public class ReadingBookService : IReadingBookService
{
    private readonly IApiClient _apiClient;
    
    public ReadingBookService(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<ApiResponse<List<ReadingBookResponse>>> GetAllAsync()
    {
        return await _apiClient.GetAsync<List<ReadingBookResponse>>("/api/series");
    }

    public async Task<ApiResponse<ReadingBookResponse>> GetByIdAsync(int id)
    {
        return await _apiClient.GetAsync<ReadingBookResponse>($"/api/series/{id}");
    }

    public async Task<ApiResponse<ReadingBookResponse>> CreateAsync(CreateReadingBookRequest request)
    {
        return await _apiClient.PostAsync<ReadingBookResponse>("/api/series", request);
    }

    public async Task<ApiResponse<bool>> DeleteAsync(int id)
    {
        return await _apiClient.DeleteAsync($"/api/series/{id}");
    }
}
```

*Nhớ đăng ký DI trong `Program.cs` / `DependencyInjection.cs`: `services.AddScoped<IReadingBookService, ReadingBookService>();`*

### Bước 3: Xây dựng UI Component (Pages)
*Đường dẫn: `Components/Pages/ReadingBook/`*

#### Màn hình danh sách (Index.razor)
Sử dụng các component dùng chung như `JoyleePageHeader` và `JoyleeDataGrid`.

```razor
@page "/readingbooks"
@inject IReadingBookService SeriesService
@using JoyleeBook.Web.Models.ReadingBook

<JoyleePageHeader Title="Danh sách Truyện" Subtitle="Quản lý toàn bộ Series">
    <HeaderActions>
        <JoyleeButton Href="/readingbooks/create" Color="Color.Primary">Thêm Mới</JoyleeButton>
    </HeaderActions>
</JoyleePageHeader>

@if (isLoading)
{
    <p><em>Đang tải dữ liệu...</em></p>
}
else
{
    <JoyleeDataGrid Items="@books" Title="Danh sách">
        <Columns>
            <PropertyColumn Property="x => x.Id" Title="ID" />
            <PropertyColumn Property="x => x.Title" Title="Tên truyện" />
            <PropertyColumn Property="x => x.Author" Title="Tác giả" />
            <TemplateColumn Title="Thao tác">
                <CellTemplate>
                    <JoyleeButton Href="@($"/readingbooks/{context.Item.Id}")" Color="Color.Info" Size="Size.Small">Xem</JoyleeButton>
                    <JoyleeButton Href="@($"/readingbooks/edit/{context.Item.Id}")" Color="Color.Warning" Size="Size.Small">Sửa</JoyleeButton>
                    <JoyleeButton OnClick="() => DeleteBook(context.Item.Id)" Color="Color.Error" Size="Size.Small">Xóa</JoyleeButton>
                </CellTemplate>
            </TemplateColumn>
        </Columns>
    </JoyleeDataGrid>
}

@code {
    private List<ReadingBookResponse>? books;
    private bool isLoading = true;

    protected override async Task OnInitializedAsync()
    {
        await LoadData();
    }

    private async Task LoadData()
    {
        isLoading = true;
        var response = await SeriesService.GetAllAsync();
        if (response.IsSuccess)
        {
            books = response.Data;
        }
        else
        {
            // Lỗi đã được IApiClient xử lý và hiển thị thông báo, ta chỉ cần bảo vệ UI khỏi null
            books = new List<ReadingBookResponse>();
        }
        isLoading = false;
    }

    private async Task DeleteBook(int id)
    {
        // Thực tế có thể dùng JoyleeDialog để hỏi xác nhận trước khi xóa
        var response = await SeriesService.DeleteAsync(id);
        if (response.IsSuccess)
        {
            await LoadData(); // Refresh UI
        }
    }
}
```

#### Màn hình tạo mới (Create.razor)
Sử dụng các component nhập liệu của MudBlazor (`MudTextField`) để đồng nhất giao diện:

```razor
@page "/readingbooks/create"
@inject IReadingBookService SeriesService
@inject NavigationManager Navigation
@using JoyleeBook.Web.Models.ReadingBook

<JoyleePageHeader Title="Thêm Truyện Mới" />

<MudPaper Class="pa-4" Elevation="1">
    <EditForm Model="request" OnValidSubmit="HandleSubmit">
        <DataAnnotationsValidator />
        <ValidationSummary class="text-danger mb-3" />

        <MudTextField @bind-Value="request.Title" Label="Tên truyện" For="@(() => request.Title)" Class="mb-3" />
        <MudTextField @bind-Value="request.Author" Label="Tác giả" For="@(() => request.Author)" Class="mb-3" />
        <MudTextField @bind-Value="request.Description" Label="Mô tả" Lines="4" Class="mb-3" />

        <div class="mt-4">
            <JoyleeButton ButtonType="ButtonType.Submit" Color="Color.Success">Lưu lại</JoyleeButton>
            <JoyleeButton Href="/readingbooks" Color="Color.Default">Hủy</JoyleeButton>
        </div>
    </EditForm>
</MudPaper>

@code {
    private CreateReadingBookRequest request = new();

    private async Task HandleSubmit()
    {
        var response = await SeriesService.CreateAsync(request);
        if (response.IsSuccess)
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

---

## 5. Kiến trúc Nâng cao & Cấu trúc Thư mục

Dự án JoyleeBook hiện đang duy trì kiến trúc cơ bản của Blazor nhưng được củng cố với **Central ApiClient**, **Interface Services**, và các cấu trúc thư mục rõ ràng.

### 5.1. Central ApiClient & Global Error Handling
Không sử dụng `HttpClient` trực tiếp trong các Service nữa. Hãy sử dụng `IApiClient` (được tiêm qua Dependency Injection).
- **Lợi ích**: Tự động bắt lỗi (Try/Catch), parse JSON, và gọi `ISnackbar` (thông báo đỏ góc phải) nếu gọi API bị lỗi 500 hoặc mất mạng.
- **Cách dùng**: 
  ```csharp
  var response = await _apiClient.GetAsync<List<Data>>("/api/...");
  if (response.IsSuccess) { /* success logic */ }
  ```
- **ApiResponse**: Tất cả kết quả trả về được bọc trong `ApiResponse<T>`, chứa `IsSuccess`, `Data`, `StatusCode`, `ErrorMessage`.

### 5.2. Interface Services
Mỗi Service gọi API phải đi kèm với một Interface (ví dụ: `IReadingBookService`), giúp dự án tuân thủ Dependency Inversion và dễ dàng mock data để test UI mà không cần backend. Tất cả Interface được đặt tại thư mục `Interfaces/`.

### 5.3. Tổ chức Thư mục Cơ bản
Mã nguồn được phân tách theo kỹ thuật (layer), nhưng vẫn gom nhóm theo domain (ví dụ: ReadingBook) bên trong:
- **`Components/Pages/ReadingBook/`**: Chứa các file UI Razor (`Index.razor`, `Create.razor`).
- **`Components/Shared/`**: Chứa các Component dùng chung (`JoyleeDataGrid`, `JoyleeDialog`).
- **`Models/ReadingBook/`**: Chứa các class DTOs cho chức năng ReadingBook.
- **`Interfaces/`**: Chứa các định nghĩa giao tiếp (`IReadingBookService.cs`).
- **`Services/`**: Chứa lớp xử lý logic gọi API (`ReadingBookService.cs`).
