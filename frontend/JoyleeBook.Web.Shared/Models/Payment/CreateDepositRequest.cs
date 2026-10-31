using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Shared.Models.Payment;

public sealed class CreateDepositRequest
{
    [Required(ErrorMessage = "Vui lòng nhập số tiền nạp.")]
    [Range(10000, 50000000, ErrorMessage = "Số tiền nạp tối thiểu là 10.000 VNĐ và tối đa là 50.000.000 VNĐ.")]
    public long AmountVnd { get; set; } = 20000;

    public string Gateway { get; set; } = "PayOS";
}
