using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.PaymentService.Api.DTOs.Requests;

public sealed class DonateRequest
{
    [Required(ErrorMessage = "Mã truyện là bắt buộc.")]
    public Guid StoryId { get; set; }

    [Required(ErrorMessage = "Số xu ủng hộ là bắt buộc.")]
    [Range(10, 10000000, ErrorMessage = "Số xu ủng hộ tối thiểu là 10 Xu và tối đa là 10.000.000 Xu.")]
    public long Coins { get; set; }

    [MaxLength(500, ErrorMessage = "Lời nhắn không được vượt quá 500 ký tự.")]
    public string? Message { get; set; }
}
