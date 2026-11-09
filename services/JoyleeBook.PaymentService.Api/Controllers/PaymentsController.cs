using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JoyleeBook.PaymentService.Api.Authentication;
using JoyleeBook.PaymentService.Api.Common.Exceptions;
using JoyleeBook.PaymentService.Api.DTOs.Requests;
using JoyleeBook.PaymentService.Api.DTOs.Responses;
using JoyleeBook.PaymentService.Api.Services.Interfaces;

namespace JoyleeBook.PaymentService.Api.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(
        IPaymentService paymentService,
        ILogger<PaymentsController> logger)
    {
        _paymentService = paymentService;
        _logger = logger;
    }

    [HttpGet("health")]
    [AllowAnonymous]
    public IActionResult Health() => Ok(new { status = "Healthy", service = "PaymentService" });

    [HttpPost("webhook")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ProcessWebhook(
        [FromBody] System.Text.Json.JsonElement payload,
        CancellationToken cancellationToken)
    {
        var result = await _paymentService.ProcessWebhookAsync(payload, cancellationToken);
        if (result.IsInvalidSignature)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid Webhook Signature",
                Detail = result.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }

        return Ok(new { success = true, message = result.Message });
    }

    [HttpPost("deposits")]
    [Authorize]
    [ProducesResponseType(typeof(DepositResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> CreateDeposit(
        [FromBody] CreateDepositRequest request,
        CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryCreate(User, out var currentUser))
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Unauthorized",
                Detail = "Danh tính người dùng không hợp lệ.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        try
        {
            var response = await _paymentService.CreateDepositAsync(currentUser.Id, request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, response);
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning("Validation failed for deposit request: {Message}", ex.Message);
            return BadRequest(new ProblemDetails
            {
                Title = "Bad Request",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (PaymentGatewayUnavailableException ex)
        {
            _logger.LogError(ex, "Payment gateway unreachable during deposit creation.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Title = "Service Unavailable",
                Detail = ex.Message,
                Status = StatusCodes.Status503ServiceUnavailable
            });
        }
    }

    [HttpGet("deposits/{orderCode:long}")]
    [Authorize]
    [ProducesResponseType(typeof(DepositResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDepositByOrderCode(long orderCode, CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryCreate(User, out var currentUser))
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Unauthorized",
                Detail = "Danh tính người dùng không hợp lệ.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var deposit = await _paymentService.GetDepositByOrderCodeAsync(orderCode, currentUser.Id, cancellationToken);
        if (deposit == null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Not Found",
                Detail = $"Không tìm thấy đơn nạp với mã {orderCode}.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(deposit);
    }

    [HttpPost("deposits/{orderCode:long}/cancel")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CancelDeposit(long orderCode, CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryCreate(User, out var currentUser))
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Unauthorized",
                Detail = "Danh tính người dùng không hợp lệ.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var success = await _paymentService.CancelDepositAsync(orderCode, currentUser.Id, null, cancellationToken);
        if (!success)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Cannot Cancel",
                Detail = "Không thể hủy đơn nạp này (đơn không tồn tại hoặc đã hoàn tất/hủy trước đó).",
                Status = StatusCodes.Status400BadRequest
            });
        }

        return Ok(new CancelDepositResponse(true, "Đã hủy đơn nạp tiền thành công."));
    }

    [HttpGet("wallet")]
    [Authorize]
    [ProducesResponseType(typeof(WalletResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetWallet(CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryCreate(User, out var currentUser))
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Unauthorized",
                Detail = "Danh tính người dùng không hợp lệ.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var wallet = await _paymentService.GetOrCreateWalletAsync(currentUser.Id, cancellationToken);
        return Ok(wallet);
    }

    [HttpGet("transactions")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<PaymentTransactionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetTransactions(CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryCreate(User, out var currentUser))
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Unauthorized",
                Detail = "Danh tính người dùng không hợp lệ.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var transactions = await _paymentService.GetUserTransactionsAsync(currentUser.Id, cancellationToken);
        return Ok(transactions);
    }

    [HttpGet("transactions/{orderCode:long}/status")]
    [Authorize]
    [ProducesResponseType(typeof(TransactionStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransactionStatus(long orderCode, CancellationToken cancellationToken)
    {
        var status = await _paymentService.GetTransactionStatusAsync(orderCode, cancellationToken);
        if (status == null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Not Found",
                Detail = $"Không tìm thấy giao dịch với mã {orderCode}.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(status);
    }

    [HttpPost("donate")]
    [Authorize]
    [ProducesResponseType(typeof(DonateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DonateToStory(
        [FromBody] DonateRequest request,
        CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryCreate(User, out var currentUser))
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Unauthorized",
                Detail = "Danh tính người dùng không hợp lệ.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        try
        {
            var response = await _paymentService.DonateToStoryAsync(currentUser.Id, request, cancellationToken);
            return Ok(response);
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning("Validation failed for donation request: {Message}", ex.Message);
            return BadRequest(new ProblemDetails
            {
                Title = "Bad Request",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Insufficient balance or invalid operation: {Message}", ex.Message);
            return BadRequest(new ProblemDetails
            {
                Title = "Insufficient Balance",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning("Story not found for donation: {Message}", ex.Message);
            return NotFound(new ProblemDetails
            {
                Title = "Not Found",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpGet("stories/{storyId:guid}/donations")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<StoryDonationItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStoryDonations(
        Guid storyId,
        CancellationToken cancellationToken)
    {
        var donations = await _paymentService.GetStoryDonationsAsync(storyId, cancellationToken);
        return Ok(donations);
    }
}
