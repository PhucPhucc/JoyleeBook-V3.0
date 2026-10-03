using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Community.Api.Entities;

// Entity bảng Ratings: 1 dòng = 1 lượt đánh giá của 1 user cho 1 truyện
public class Rating
{
    public Guid Id { get; set; }

    [Required]
    // Id truyện bên Series service (chỉ lưu Id, không join khác database)
    public Guid SeriesId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    [Range(1, 5, ErrorMessage = "Điểm đánh giá phải từ 1 đến 5 sao.")]
    // Số sao 1-5
    public int Score { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
