using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.PaymentService.Api.DTOs.Requests;

public sealed class CreateDepositRequest
{
    [Required(ErrorMessage = "Số tiền nạp là bắt buộc.")]
    [Range(10000, 50000000, ErrorMessage = "Số tiền nạp tối thiểu là 10.000 VNĐ và tối đa là 50.000.000 VNĐ.")]
    public long AmountVnd { get; set; }

    public string? Gateway { get; set; } = "PayOS";
}
