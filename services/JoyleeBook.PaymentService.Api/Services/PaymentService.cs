using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using JoyleeBook.PaymentService.Api.Data;
using JoyleeBook.PaymentService.Api.DTOs;
using JoyleeBook.PaymentService.Api.DTOs.Requests;
using JoyleeBook.PaymentService.Api.DTOs.Responses;
using JoyleeBook.PaymentService.Api.Entities;
using JoyleeBook.PaymentService.Api.Services.Interfaces;
using JoyleeBook.PaymentService.Api.Services.Options;

namespace JoyleeBook.PaymentService.Api.Services;

public sealed class PaymentService(
    PaymentDbContext dbContext,
    IPayOsService payOsService,
    ISeriesServiceClient seriesServiceClient,
    IOptions<PaymentOptions> paymentOptions,
    ILogger<PaymentService> logger,
    TimeProvider timeProvider) : IPaymentService
{
    private readonly PaymentOptions _paymentOptions = paymentOptions.Value;

    public async Task<DepositResponse> CreateDepositAsync(
        Guid userId,
        CreateDepositRequest request,
        CancellationToken cancellationToken = default)
    {
        // AC-02: Validation
        if (request.AmountVnd < _paymentOptions.MinDepositAmountVnd)
        {
            throw new ValidationException(
                $"Số tiền nạp tối thiểu là {_paymentOptions.MinDepositAmountVnd:N0} VNĐ.");
        }

        if (request.AmountVnd > _paymentOptions.MaxDepositAmountVnd)
        {
            throw new ValidationException(
                $"Số tiền nạp tối đa là {_paymentOptions.MaxDepositAmountVnd:N0} VNĐ.");
        }

        // Quy đổi số xu
        var coins = (long)Math.Floor(request.AmountVnd * _paymentOptions.VndToCoinRate);
        if (coins <= 0)
        {
            throw new ValidationException("Số tiền nạp quy đổi ra xu không hợp lệ.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiredAt = now.AddMinutes(15);

        // Sinh orderCode (15 chữ số: yyMMddHHmmss + 3 số ngẫu nhiên)
        var orderCode = GenerateOrderCode(now);

        // Mô tả tối đa 25 ký tự không dấu theo chuẩn PayOS
        var description = $"Nap {coins} xu JoyleeBook";
        if (description.Length > 25)
        {
            description = description[..25];
        }

        // AC-01 & AC-03: Gọi PayOS
        var payLinkResult = await payOsService.CreatePaymentLinkAsync(
            orderCode,
            request.AmountVnd,
            description,
            cancellationToken);

        // Lưu transaction Pending
        var transaction = new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            OrderCode = orderCode,
            UserId = userId,
            AmountVnd = request.AmountVnd,
            Coins = coins,
            Status = PaymentTransactionStatus.Pending,
            PaymentGateway = string.IsNullOrWhiteSpace(request.Gateway) ? "PayOS" : request.Gateway,
            PaymentUrl = payLinkResult.CheckoutUrl,
            QrCode = payLinkResult.QrCode,
            CreatedAtUtc = now,
            ExpiredAtUtc = expiredAt
        };

        dbContext.PaymentTransactions.Add(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Deposit request created: TransactionId={TransactionId}, OrderCode={OrderCode}, UserId={UserId}, Amount={AmountVnd}, Coins={Coins}",
            transaction.Id, transaction.OrderCode, userId, transaction.AmountVnd, transaction.Coins);

        return new DepositResponse(
            transaction.Id,
            transaction.OrderCode,
            transaction.AmountVnd,
            transaction.Coins,
            transaction.Status,
            transaction.PaymentUrl,
            transaction.QrCode,
            payLinkResult.QrCodeDataUrl,
            payLinkResult.AccountNumber,
            payLinkResult.AccountName,
            payLinkResult.Bin,
            description,
            transaction.ExpiredAtUtc);
    }

    public async Task<WalletResponse> GetOrCreateWalletAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var wallet = await dbContext.Wallets
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.UserId == userId, cancellationToken);

        if (wallet == null)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;
            wallet = new Wallet
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Balance = 0,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            dbContext.Wallets.Add(wallet);
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Có thể bị race condition khi 2 request cùng gọi GetOrCreate, đọc lại từ DB
                dbContext.Entry(wallet).State = EntityState.Detached;
                wallet = await dbContext.Wallets
                    .AsNoTracking()
                    .FirstAsync(w => w.UserId == userId, cancellationToken);
            }
        }

        return new WalletResponse(wallet.UserId, wallet.Balance, wallet.UpdatedAtUtc);
    }

    public async Task<IReadOnlyList<PaymentTransactionResponse>> GetUserTransactionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var transactions = await dbContext.PaymentTransactions
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Take(50)
            .Select(t => new PaymentTransactionResponse(
                t.Id,
                t.OrderCode,
                t.AmountVnd,
                t.Coins,
                t.Status,
                t.PaymentUrl,
                t.CreatedAtUtc,
                t.CompletedAtUtc))
            .ToListAsync(cancellationToken);

        return transactions;
    }

    public async Task<TransactionStatusResponse?> GetTransactionStatusAsync(
        long orderCode,
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.PaymentTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.OrderCode == orderCode, cancellationToken);

        if (transaction == null)
            return null;

        return new TransactionStatusResponse(
            transaction.OrderCode,
            transaction.Status,
            transaction.AmountVnd,
            transaction.Coins,
            transaction.CompletedAtUtc);
    }

    public async Task<DepositResponse?> GetDepositByOrderCodeAsync(
        long orderCode,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.PaymentTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.OrderCode == orderCode && t.UserId == userId, cancellationToken);

        if (transaction == null)
            return null;

        var qrDataUrl = !string.IsNullOrEmpty(transaction.QrCode)
            ? payOsService.GenerateQrSvgDataUrl(transaction.QrCode)
            : null;

        return new DepositResponse(
            transaction.Id,
            transaction.OrderCode,
            transaction.AmountVnd,
            transaction.Coins,
            transaction.Status,
            transaction.PaymentUrl,
            transaction.QrCode,
            qrDataUrl,
            null,
            null,
            null,
            $"Nap {transaction.Coins} xu JoyleeBook",
            transaction.ExpiredAtUtc);
    }

    public async Task<bool> CancelDepositAsync(
        long orderCode,
        Guid userId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.PaymentTransactions
            .FirstOrDefaultAsync(t => t.OrderCode == orderCode && t.UserId == userId, cancellationToken);

        if (transaction == null)
            return false;

        if (PaymentTransactionStatus.IsFinal(transaction.Status))
            return false;

        var now = timeProvider.GetUtcNow().UtcDateTime;
        transaction.Status = PaymentTransactionStatus.Cancelled;
        transaction.FailureReason = string.IsNullOrWhiteSpace(reason) ? "Người dùng chủ động hủy giao dịch." : reason;
        transaction.CompletedAtUtc = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        // Hủy link thanh toán trên PayOS (nếu có thể)
        await payOsService.CancelPaymentLinkAsync(orderCode, transaction.FailureReason, cancellationToken);

        logger.LogInformation("Giao dịch OrderCode={OrderCode} đã bị hủy bởi UserId={UserId}.", orderCode, userId);
        return true;
    }

    public async Task<DonateResponse> DonateToStoryAsync(
        Guid senderUserId,
        DonateRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Coins < 10)
        {
            throw new ValidationException("Số xu ủng hộ tối thiểu là 10 xu.");
        }

        // Lấy thông tin truyện từ SeriesService
        var series = await seriesServiceClient.GetSeriesAsync(request.StoryId, cancellationToken);
        if (series == null)
        {
            throw new KeyNotFoundException("Không tìm thấy thông tin truyện.");
        }

        if (series.IsDeleted)
        {
            throw new ValidationException("Truyện này đã bị xóa, không thể ủng hộ.");
        }

        if (series.AuthorId == senderUserId)
        {
            throw new ValidationException("Bạn không thể tự ủng hộ truyện của chính mình.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var dbTx = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            // 1. Kiểm tra ví người gửi
            var senderWallet = await dbContext.Wallets
                .FirstOrDefaultAsync(w => w.UserId == senderUserId, cancellationToken);

            if (senderWallet == null || senderWallet.Balance < request.Coins)
            {
                var currentBalance = senderWallet?.Balance ?? 0;
                throw new InvalidOperationException($"Số dư ví của bạn không đủ ({currentBalance:N0} xu). Vui lòng nạp thêm xu để ủng hộ truyện.");
            }

            // 2. Lấy hoặc tạo ví tác giả
            var authorWallet = await dbContext.Wallets
                .FirstOrDefaultAsync(w => w.UserId == series.AuthorId, cancellationToken);

            if (authorWallet == null)
            {
                authorWallet = new Wallet
                {
                    Id = Guid.NewGuid(),
                    UserId = series.AuthorId,
                    Balance = 0,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                };
                dbContext.Wallets.Add(authorWallet);
            }

            // 3. Trừ xu ví người gửi, cộng xu ví tác giả
            senderWallet.Balance -= request.Coins;
            senderWallet.UpdatedAtUtc = now;

            authorWallet.Balance += request.Coins;
            authorWallet.UpdatedAtUtc = now;

            // 4. Tạo DonationTransaction
            var donation = new DonationTransaction
            {
                Id = Guid.NewGuid(),
                SenderUserId = senderUserId,
                AuthorId = series.AuthorId,
                StoryId = request.StoryId,
                Coins = request.Coins,
                Message = string.IsNullOrWhiteSpace(request.Message) ? null : request.Message.Trim(),
                CreatedAtUtc = now
            };
            dbContext.DonationTransactions.Add(donation);

            // 5. Ghi nhận lịch sử cho người gửi (DonateSend)
            var senderHistory = new WalletTransactionHistory
            {
                Id = Guid.NewGuid(),
                UserId = senderUserId,
                Type = WalletTransactionType.DonateSend,
                Amount = -request.Coins,
                BalanceAfter = senderWallet.Balance,
                ReferenceType = "DonationTransaction",
                ReferenceId = donation.Id,
                Description = $"Ủng hộ truyện \"{series.Title}\" (-{request.Coins:N0} xu)",
                CreatedAtUtc = now
            };
            dbContext.WalletTransactionHistories.Add(senderHistory);

            // 6. Ghi nhận lịch sử cho tác giả (DonateReceive)
            var authorHistory = new WalletTransactionHistory
            {
                Id = Guid.NewGuid(),
                UserId = series.AuthorId,
                Type = WalletTransactionType.DonateReceive,
                Amount = request.Coins,
                BalanceAfter = authorWallet.Balance,
                ReferenceType = "DonationTransaction",
                ReferenceId = donation.Id,
                Description = $"Nhận ủng hộ từ độc giả cho truyện \"{series.Title}\" (+{request.Coins:N0} xu)",
                CreatedAtUtc = now
            };
            dbContext.WalletTransactionHistories.Add(authorHistory);

            await dbContext.SaveChangesAsync(cancellationToken);
            await dbTx.CommitAsync(cancellationToken);

            logger.LogInformation(
                "Donation processed: DonationId={DonationId}, Sender={SenderUserId}, Author={AuthorId}, Story={StoryId}, Coins={Coins}",
                donation.Id, senderUserId, series.AuthorId, request.StoryId, request.Coins);

            return new DonateResponse(
                donation.Id,
                donation.StoryId,
                donation.Coins,
                donation.Message,
                senderWallet.Balance,
                now);
        });
    }

    public async Task<IReadOnlyList<StoryDonationItemResponse>> GetStoryDonationsAsync(
        Guid storyId,
        CancellationToken cancellationToken = default)
    {
        var donations = await dbContext.DonationTransactions
            .AsNoTracking()
            .Where(d => d.StoryId == storyId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .Take(50)
            .Select(d => new StoryDonationItemResponse(
                d.Id,
                d.SenderUserId,
                d.Coins,
                d.Message,
                d.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return donations;
    }

    public async Task<WebhookProcessResult> ProcessWebhookAsync(JsonElement rootElement, CancellationToken cancellationToken = default)
    {
        // AC-03: Kiểm tra chữ ký & data
        if (!rootElement.TryGetProperty("signature", out var sigElem) || string.IsNullOrWhiteSpace(sigElem.GetString()))
        {
            logger.LogWarning("SECURITY ALERT: Webhook request missing signature. Request rejected.");
            return WebhookProcessResult.InvalidSignature("Thiếu chữ ký webhook.");
        }

        var signature = sigElem.GetString()!;
        if (!rootElement.TryGetProperty("data", out var dataElem))
        {
            logger.LogWarning("SECURITY ALERT: Webhook request missing data payload.");
            return WebhookProcessResult.InvalidSignature("Dữ liệu webhook không hợp lệ.");
        }

        // Xác thực chữ ký HMAC-SHA256 chuẩn PayOS
        var isValid = payOsService.VerifyWebhookSignature(dataElem, signature);
        if (!isValid)
        {
            logger.LogWarning("SECURITY ALERT: Webhook request contains invalid or tampered signature! Signature={Signature}", signature);
            return WebhookProcessResult.InvalidSignature("Chữ ký webhook không hợp lệ hoặc đã bị thay đổi.");
        }

        // Đọc orderCode
        if (!dataElem.TryGetProperty("orderCode", out var orderCodeElem) || !orderCodeElem.TryGetInt64(out var orderCode))
        {
            logger.LogWarning("Webhook PayOS không chứa orderCode hợp lệ.");
            return WebhookProcessResult.Success("Bỏ qua vì orderCode không hợp lệ.");
        }

        var transaction = await dbContext.PaymentTransactions
            .FirstOrDefaultAsync(t => t.OrderCode == orderCode, cancellationToken);

        if (transaction == null)
        {
            logger.LogWarning("Không tìm thấy giao dịch với OrderCode={OrderCode} từ Webhook PayOS.", orderCode);
            return WebhookProcessResult.Success("Không tìm thấy giao dịch trong hệ thống.");
        }

        // AC-04: Xử lý trùng lặp (Idempotency) - Nếu đã xử lý rồi thì trả về 200 không cộng tiền lần 2
        if (PaymentTransactionStatus.IsFinal(transaction.Status))
        {
            logger.LogInformation(
                "Idempotency: Webhook cho OrderCode={OrderCode} đã được xử lý trước đó với trạng thái={Status}. Trả về HTTP 200 mà không cộng tiền lần hai.",
                orderCode, transaction.Status);
            return WebhookProcessResult.Success("Giao dịch đã được xử lý trước đó.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        // Đọc mã kết quả từ webhook payload (code == "00" là thành công)
        var rootCode = rootElement.TryGetProperty("code", out var rc) ? rc.GetString() : null;
        var dataCode = dataElem.TryGetProperty("code", out var dc) ? dc.GetString() : null;
        var desc = rootElement.TryGetProperty("desc", out var de) ? de.GetString() 
                   ?? (dataElem.TryGetProperty("desc", out var dde) ? dde.GetString() : null) 
                   : "Unknown";

        var isPaymentSuccessful = (rootCode == "00" || string.IsNullOrEmpty(rootCode)) && 
                                  (dataCode == "00" || string.IsNullOrEmpty(dataCode));

        // AC-02: Xử lý webhook thất bại hoặc bị hủy
        if (!isPaymentSuccessful)
        {
            var isCancelled = desc?.Contains("cancel", StringComparison.OrdinalIgnoreCase) == true;
            transaction.Status = isCancelled ? PaymentTransactionStatus.Cancelled : PaymentTransactionStatus.Failed;
            transaction.FailureReason = desc;
            transaction.CompletedAtUtc = now;

            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Xử lý webhook giao dịch thất bại/hủy (AC-02): OrderCode={OrderCode}, Status={Status}, Lý do: {Reason}. Không thay đổi số dư ví người dùng.",
                orderCode, transaction.Status, desc);

            return WebhookProcessResult.Success($"Đã cập nhật trạng thái đơn sang {transaction.Status}.");
        }

        // AC-01: Xử lý webhook thành công
        var reference = dataElem.TryGetProperty("reference", out var refElem) ? refElem.GetString() : null;

        transaction.Status = PaymentTransactionStatus.Success;
        transaction.CompletedAtUtc = now;
        transaction.ExternalTransactionId = reference;

        // Cộng xu vào ví người dùng
        var wallet = await dbContext.Wallets
            .FirstOrDefaultAsync(w => w.UserId == transaction.UserId, cancellationToken);

        if (wallet == null)
        {
            wallet = new Wallet
            {
                Id = Guid.NewGuid(),
                UserId = transaction.UserId,
                Balance = transaction.Coins,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            dbContext.Wallets.Add(wallet);
        }
        else
        {
            wallet.Balance += transaction.Coins;
            wallet.UpdatedAtUtc = now;
        }

        // Ghi nhận lịch sử biến động số dư
        var history = new WalletTransactionHistory
        {
            Id = Guid.NewGuid(),
            UserId = transaction.UserId,
            Type = WalletTransactionType.Deposit,
            Amount = transaction.Coins,
            BalanceAfter = wallet.Balance,
            ReferenceType = "PaymentTransaction",
            ReferenceId = transaction.Id,
            Description = $"Nạp {transaction.Coins:N0} xu qua PayOS (Đơn {transaction.OrderCode})",
            CreatedAtUtc = now
        };
        dbContext.WalletTransactionHistories.Add(history);

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Xử lý webhook PayOS thành công (AC-01): OrderCode={OrderCode}, UserId={UserId}, +{Coins} xu. Số dư mới: {NewBalance}",
            orderCode, transaction.UserId, transaction.Coins, wallet.Balance);

        return WebhookProcessResult.Success("Đã xử lý thanh toán và cộng xu vào ví thành công.");
    }

    private static long GenerateOrderCode(DateTime now)
    {
        // yyMMddHHmmss: 12 digits
        var prefix = long.Parse(now.ToString("yyMMddHHmmss"));
        var randomSuffix = Random.Shared.Next(100, 999);
        return prefix * 1000 + randomSuffix;
    }
}
