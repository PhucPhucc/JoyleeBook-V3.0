using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Shared.Models.Payment;

public sealed class DonateRequest
{
    [Required]
    public Guid StoryId { get; set; }

    [Range(10, 10000000, ErrorMessage = "Số xu ủng hộ tối thiểu là 10 xu.")]
    public long Coins { get; set; } = 50;

    [MaxLength(500, ErrorMessage = "Lời nhắn không được vượt quá 500 ký tự.")]
    public string? Message { get; set; }
}
