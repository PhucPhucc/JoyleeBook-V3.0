using JoyleeBook.Web.Models.ReadingBook;
using JoyleeBook.Web.Models.Common;

namespace JoyleeBook.Web.Interfaces;

public interface IReadingBookService
{
    Task<ApiResponse<List<TeacherResponse>>> GetTeachersAsync();
}
