using System.Net;
using System.Text;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using MudBlazor.Extensions;
using JoyleeBook.Web.Components.Shared;
using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Series;
using JoyleeBook.Web.Services;
using JoyleeBook.Web.Services.Common;
using Detail = JoyleeBook.Web.Components.Pages.Series.Detail;
using Listing = JoyleeBook.Web.Components.Pages.Series.Index;
using Xunit;

namespace JoyleeBook.Web.Tests;

public sealed class SeriesTests : TestContext
{
    private readonly FakeSeriesService _service = new();

    public SeriesTests()
    {
        Services.AddMudServices();
        Services.AddSingleton<ISeriesService>(_service);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void DetailShowsOnlyApiDataAndEscapesDescription()
    {
        var item = Sample("Truyện thử nghiệm");
        item.Description = "<script>alert(1)</script>";
        _service.Get = (_, _) => Task.FromResult(ApiResponse<SeriesResponse>.Success(item));
        var cut = RenderComponent<Detail>(p => p.Add(x => x.Id, item.Id));
        cut.WaitForAssertion(() => Assert.Equal(item.Title, cut.Find("h1").TextContent));
        Assert.Equal(item.Description, cut.Find(".description").TextContent);
        Assert.Empty(cut.FindAll("script"));
        Assert.Contains(item.AuthorId.ToString(), cut.Markup);
        Assert.Contains("Chưa xuất bản", cut.Markup);
        Assert.Contains("Chưa có ảnh bìa", cut.Markup);
        Assert.DoesNotContain("_series", cut.Markup);
    }

    [Fact]
    public void DetailShows404WithoutRetryAndProvidesReturnLink()
    {
        _service.Get = (_, _) => Task.FromResult(ApiResponse<SeriesResponse>.Fail("Missing", 404));
        var cut = RenderComponent<Detail>(p => p.Add(x => x.Id, Guid.NewGuid()));
        cut.WaitForAssertion(() => Assert.Contains("Không tìm thấy bộ truyện", cut.Markup));
        Assert.Empty(cut.FindAll("button"));
        Assert.Equal("/series", cut.Find(".jl-feedback a").GetAttribute("href"));
    }

    [Fact]
    public void DetailRetriesFailureAndShowsSuccess()
    {
        var fail = true;
        _service.Get = (_, _) => Task.FromResult(fail
            ? ApiResponse<SeriesResponse>.Fail("Máy chủ tạm thời không sẵn sàng.", 503)
            : ApiResponse<SeriesResponse>.Success(Sample("Đã tải lại")));
        var cut = RenderComponent<Detail>(p => p.Add(x => x.Id, Guid.NewGuid()));
        cut.WaitForAssertion(() => Assert.Contains("Máy chủ tạm thời không sẵn sàng.", cut.Markup));
        fail = false;
        cut.Find("button").Click();
        cut.WaitForAssertion(() => Assert.Equal("Đã tải lại", cut.Find("h1").TextContent));
    }

    [Fact]
    public async Task RouteChangeCancelsOldRequestAndIgnoresLateResponse()
    {
        var oldId = Guid.NewGuid();
        var pending = new TaskCompletionSource<ApiResponse<SeriesResponse>>();
        CancellationToken oldToken = default;
        _service.Get = (id, ct) =>
        {
            if (id == oldId) { oldToken = ct; return pending.Task; }
            return Task.FromResult(ApiResponse<SeriesResponse>.Success(Sample("Series mới")));
        };
        var cut = RenderComponent<Detail>(p => p.Add(x => x.Id, oldId));
        Assert.NotEmpty(cut.FindAll("[aria-busy=true]"));
        cut.SetParametersAndRender(p => p.Add(x => x.Id, Guid.NewGuid()));
        Assert.True(oldToken.IsCancellationRequested);
        cut.WaitForAssertion(() => Assert.Equal("Series mới", cut.Find("h1").TextContent));
        await cut.InvokeAsync(() => pending.SetResult(ApiResponse<SeriesResponse>.Success(Sample("Dữ liệu cũ"))));
        Assert.Equal("Series mới", cut.Find("h1").TextContent);
    }

    [Fact]
    public void LeavingDetailCancelsRequest()
    {
        CancellationToken token = default;
        _service.Get = (_, ct) => { token = ct; return new TaskCompletionSource<ApiResponse<SeriesResponse>>().Task; };
        var cut = RenderComponent<Detail>(p => p.Add(x => x.Id, Guid.NewGuid()));
        DisposeComponents();
        Assert.True(token.IsCancellationRequested);
    }

    [Fact]
    public async Task ListingFiltersAndResetsPagination()
    {
        _service.Items = Enumerable.Range(1, 13).Select(i => Sample($"Truyện {i:00}")).ToList();
        var cut = RenderComponent<Listing>();
        cut.WaitForAssertion(() => Assert.Equal(12, cut.FindAll("article").Count));
        Assert.Equal(-1, cut.FindComponent<MudSelect<int>>().Instance.GetState(x => x.Value));
        Assert.Contains("Thao tác với", cut.Find("article button").GetAttribute("aria-label"));
        cut.Find("[aria-label='Trang tiếp theo']").Click();
        Assert.Single(cut.FindAll("article"));
        Assert.Equal("Truyện 13", cut.Find("h2").TextContent);
        cut.Find("input").Input("truyen 01");
        cut.WaitForAssertion(() => Assert.Equal("Truyện 01", cut.Find("h2").TextContent));
        Assert.True(cut.Find("[aria-label='Trang trước']").HasAttribute("disabled"));
        await cut.InvokeAsync(() => cut.FindComponent<MudSelect<int>>().Instance.ValueChanged.InvokeAsync(0));
        cut.WaitForAssertion(() => Assert.Contains("Không tìm thấy bộ truyện", cut.Markup));
    }

    [Fact]
    public void ListingDistinguishesEmptyFromServerFailure()
    {
        var cut = RenderComponent<Listing>();
        cut.WaitForAssertion(() => Assert.Contains("Chưa có bộ truyện nào", cut.Markup));
        cut.Dispose();
        _service.ListError = true;
        var failed = RenderComponent<Listing>();
        failed.WaitForAssertion(() => Assert.Contains("Chưa thể tải bộ truyện", failed.Markup));
        Assert.DoesNotContain("Chưa có bộ truyện nào", failed.Markup);
    }

    [Fact]
    public void CoverHandlesFailedImageAndResetsWhenSourceChanges()
    {
        var cut = RenderComponent<JoyleeCover>(p => p.Add(x => x.Source, "https://example.com/cover.jpg").Add(x => x.Title, "Tên truyện"));
        Assert.Equal("Bìa truyện Tên truyện", cut.Find("img").GetAttribute("alt"));
        cut.Find("img").TriggerEvent("onerror", new Microsoft.AspNetCore.Components.Web.ErrorEventArgs());
        Assert.Empty(cut.FindAll("img"));
        Assert.Contains("Chưa có ảnh bìa", cut.Markup);
        cut.SetParametersAndRender(p => p.Add(x => x.Source, "https://example.com/new.jpg"));
        Assert.Single(cut.FindAll("img"));
    }

    [Fact]
    public void LoadingButtonDoesNotNavigateOrInvokeAction()
    {
        var clicks = 0;
        var cut = RenderComponent<JoyleeButton>(p => p.Add(x => x.Loading, true).Add(x => x.Href, "/series/create")
            .Add(x => x.OnClick, () => clicks++).AddChildContent("Lưu"));
        Assert.Empty(cut.FindAll("a[href]"));
        Assert.True(cut.Find("button").HasAttribute("disabled"));
        cut.Find("button").Click();
        Assert.Equal(0, clicks);
    }

    [Theory]
    [InlineData(404)]
    [InlineData(500)]
    public async Task ApiClientPreservesStatusButDoesNotExposeResponseBody(int status)
    {
        using var http = new HttpClient(new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage((HttpStatusCode)status)
        { Content = new StringContent("internal secret connection details") }))) { BaseAddress = new Uri("http://localhost:5081") };
        var client = new ApiClient(http, Services.GetRequiredService<ISnackbar>());
        var result = await client.GetAsync<SeriesResponse>("/api/series/anything");
        Assert.False(result.IsSuccess);
        Assert.Equal(status, result.StatusCode);
        Assert.DoesNotContain("secret", result.ErrorMessage);
        Assert.Empty(Services.GetRequiredService<ISnackbar>().ShownSnackbars);
    }

    [Fact]
    public async Task ApiClientPropagatesCancellationWithoutSnackbar()
    {
        using var cts = new CancellationTokenSource();
        using var http = new HttpClient(new StubHandler(async (_, ct) =>
        {
            cts.Cancel();
            await Task.Delay(1000, ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        })) { BaseAddress = new Uri("http://localhost:5081") };
        var client = new ApiClient(http, Services.GetRequiredService<ISnackbar>());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetAsync<SeriesResponse>("/api/series", cts.Token));
        Assert.Empty(Services.GetRequiredService<ISnackbar>().ShownSnackbars);
    }

    [Fact]
    public async Task ApiClientRejectsInvalidJson()
    {
        using var http = new HttpClient(new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        { Content = new StringContent("not-json", Encoding.UTF8, "application/json") }))) { BaseAddress = new Uri("http://localhost:5081") };
        var result = await new ApiClient(http, Services.GetRequiredService<ISnackbar>()).GetAsync<SeriesResponse>("/api/series");
        Assert.Equal(502, result.StatusCode);
    }

    [Fact]
    public void ThemePreferenceResolvesSystemAndKeepsExplicitChoice()
    {
        var state = new ThemeState();
        state.Set("system", true); Assert.True(state.IsDark);
        state.Set("light", true); Assert.False(state.IsDark);
        state.Set("dark", false); Assert.True(state.IsDark);
        state.Set("corrupted-storage", false); Assert.False(state.IsDark);
        state.Set("corrupted-storage", true); Assert.True(state.IsDark);
    }

    private static SeriesResponse Sample(string title) => new()
    {
        Id = Guid.NewGuid(), AuthorId = Guid.NewGuid(), Title = title, Description = "Giới thiệu", CoverImageUrl = "invalid",
        Status = 1, CreatedAt = new DateTime(2026, 9, 24), UpdatedAt = new DateTime(2026, 9, 24)
    };

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken);
    }

    private sealed class FakeSeriesService : ISeriesService
    {
        public List<SeriesResponse> Items { get; set; } = new();
        public bool ListError { get; set; }
        public Func<Guid, CancellationToken, Task<ApiResponse<SeriesResponse>>> Get { get; set; } = (_, _) => Task.FromResult(ApiResponse<SeriesResponse>.Success(Sample("Mẫu")));
        public Task<ApiResponse<List<SeriesResponse>>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult(ListError ? ApiResponse<List<SeriesResponse>>.Fail("Không thể kết nối.", 503) : ApiResponse<List<SeriesResponse>>.Success(Items));
        public Task<ApiResponse<SeriesResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Get(id, cancellationToken);
        public Task<ApiResponse<SeriesResponse>> CreateAsync(CreateSeriesRequest request) => throw new NotSupportedException();
        public Task<ApiResponse<SeriesResponse>> UpdateAsync(Guid id, UpdateSeriesRequest request) => throw new NotSupportedException();
        public Task<ApiResponse<bool>> DeleteAsync(Guid id) => throw new NotSupportedException();
    }
}
