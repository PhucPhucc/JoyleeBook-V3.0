using JoyleeBook.Web.Models.ReadingBook;
using JoyleeBook.Web.Models.Common;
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

    public async Task<ApiResponse<List<TeacherResponse>>> GetTeachersAsync()
    {
        return await _apiClient.GetAsync<List<TeacherResponse>>("http://localhost:5274/api/Teachers");
    }
}
