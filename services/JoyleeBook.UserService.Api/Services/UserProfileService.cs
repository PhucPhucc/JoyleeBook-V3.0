using JoyleeBook.UserService.Api.Authentication;
using JoyleeBook.UserService.Api.Common;
using JoyleeBook.UserService.Api.DTOs.Requests;
using JoyleeBook.UserService.Api.DTOs.Responses;
using JoyleeBook.UserService.Api.Entities;
using JoyleeBook.UserService.Api.Repositories.Interfaces;
using JoyleeBook.UserService.Api.Services.Interfaces;

namespace JoyleeBook.UserService.Api.Services;

public sealed class UserProfileService : IUserProfileService
{
    private readonly IUserProfileRepository _profiles;
    private readonly IAuthAccountClient _authAccounts;
    private readonly IMediaServiceClient _mediaServiceClient;
    private readonly TimeProvider _timeProvider;

    public UserProfileService(
        IUserProfileRepository profiles,
        IAuthAccountClient authAccounts,
        IMediaServiceClient mediaServiceClient,
        TimeProvider timeProvider)
    {
        _profiles = profiles;
        _authAccounts = authAccounts;
        _mediaServiceClient = mediaServiceClient;
        _timeProvider = timeProvider;
    }
    /// <summary>
    /// Chỉ đọc: người dùng chưa lưu hồ sơ nhận các trường trống, không tạo bản ghi.
    /// Thông tin tài khoản (email, ngày tham gia, điều khoản tác giả) lấy song song từ Authentication API.
    /// </summary>
    public async Task<Result<ProfileResponse>> GetAsync(
        CurrentUser currentUser,
        string authorization,
        CancellationToken cancellationToken)
    {
        var accountTask = _authAccounts.GetAccountAsync(authorization, cancellationToken);
        var profile = await _profiles.GetByUserIdAsync(currentUser.Id, cancellationToken);
        var account = await accountTask;
        if (account.IsFailure && account.Error.Type == ErrorType.Unauthorized)
        {
            return Result<ProfileResponse>.Failure(account.Error);
        }

        return Result<ProfileResponse>.Success(ToResponse(
            profile ?? new UserProfile { UserId = currentUser.Id },
            currentUser,
            account.IsSuccess ? account.Value : null));
    }

    /// <summary>
    /// Email thuộc Authentication nên được đổi ở đó trước; nếu thất bại thì không lưu hồ sơ.
    /// Lần lưu đầu tiên chèn thẳng hồ sơ đầy đủ.
    /// </summary>
    public async Task<Result<ProfileResponse>> UpdateAsync(
        CurrentUser currentUser,
        UpdateProfileRequest request,
        string authorization,
        CancellationToken cancellationToken)
    {
        if (request.AvatarFile != null && request.AvatarFile.Length > 0)
        {
            var uploadedUrl = await _mediaServiceClient.UploadImageAsync(
                request.AvatarFile,
                "joyleebook/avatars",
                currentUser.Id.ToString(),
                cancellationToken);

            if (string.IsNullOrWhiteSpace(uploadedUrl))
            {
                return Result<ProfileResponse>.Failure(Error.Failure("Profile.AvatarUploadFailed", "Không thể tải lên ảnh đại diện."));
            }

            request.AvatarUrl = uploadedUrl;
        }

        AccountInfo? account = null;
        if (request.Email is not null)
        {
            var emailResult = await _authAccounts.UpdateEmailAsync(
                authorization, request.Email.Trim(), request.CurrentPassword, cancellationToken);
            if (emailResult.IsFailure)
            {
                return Result<ProfileResponse>.Failure(emailResult.Error);
            }

            account = emailResult.Value;
        }

        var now = _timeProvider.GetUtcNow();
        var profile = await _profiles.GetByUserIdAsync(currentUser.Id, cancellationToken);
        if (profile is null)
        {
            profile = new UserProfile { UserId = currentUser.Id, CreatedAtUtc = now };
            Apply(profile, request, now);
            if (await _profiles.TryAddAsync(profile, cancellationToken))
            {
                return Result<ProfileResponse>.Success(ToResponse(
                    profile, currentUser, account ?? await TryGetAccountAsync(authorization, cancellationToken)));
            }

            // Một request đồng thời đã tạo hồ sơ trước; cập nhật bản ghi đó.
            profile = await _profiles.GetByUserIdAsync(currentUser.Id, cancellationToken);
            if (profile is null)
            {
                return Result<ProfileResponse>.Failure(Error.Failure("Profile.SaveFailed", "Không thể lưu hồ sơ."));
            }
        }

        Apply(profile, request, now);
        await _profiles.SaveChangesAsync(cancellationToken);
        return Result<ProfileResponse>.Success(ToResponse(
            profile, currentUser, account ?? await TryGetAccountAsync(authorization, cancellationToken)));
    }

    private async Task<AccountInfo?> TryGetAccountAsync(string authorization, CancellationToken cancellationToken)
    {
        var account = await _authAccounts.GetAccountAsync(authorization, cancellationToken);
        return account.IsSuccess ? account.Value : null;
    }

    private static void Apply(UserProfile profile, UpdateProfileRequest request, DateTimeOffset now)
    {
        profile.DisplayName = Clean(request.DisplayName);
        profile.Bio = Clean(request.Bio);
        profile.AvatarUrl = Clean(request.AvatarUrl);
        profile.UpdatedAtUtc = now;
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // Username và role lấy từ token hiện tại vì Authentication là nguồn của hai giá trị này.
    private static ProfileResponse ToResponse(UserProfile profile, CurrentUser currentUser, AccountInfo? account) => new(
        profile.UserId,
        currentUser.Username,
        currentUser.Role,
        profile.DisplayName,
        profile.Bio,
        profile.AvatarUrl,
        profile.UpdatedAtUtc,
        account is null
            ? null
            : new ProfileAccountResponse(
                account.Email,
                account.CreatedAtUtc,
                account.AuthorTermsVersion,
                account.AuthorTermsAcceptedAtUtc,
                account.PendingEmail));
}
