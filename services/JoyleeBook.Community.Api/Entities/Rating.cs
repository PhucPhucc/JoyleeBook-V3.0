using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Community.Api.Entities;

public class Rating
{
    public Guid Id { get; set; }

    [Required]
    public Guid StoryId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    [Range(1, 5, ErrorMessage = "Điểm đánh giá phải từ 1 đến 5 sao.")]
    public int Score { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
