using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Models.Series;

public class SeriesResponse
{
    public Guid Id { get; set; }
    public Guid AuthorId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CoverImageUrl { get; set; } = string.Empty;
    public int Status { get; set; }
    public bool IsPublish { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public string StatusLabel => Status switch { 0 => "Hoàn thành", 1 => "Đang tiến hành", _ => "Chưa xác định" };

    public List<JoyleeBook.Web.Models.Genre.GenreResponse> Genres { get; set; } = new();
}
