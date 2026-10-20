using JoyleeBook.UserService.Api.Authentication;
using JoyleeBook.UserService.Api.Common;
using JoyleeBook.UserService.Api.DTOs.Requests;
using JoyleeBook.UserService.Api.DTOs.Responses;
using JoyleeBook.UserService.Api.Entities;
using JoyleeBook.UserService.Api.Repositories.Interfaces;
using JoyleeBook.UserService.Api.Services.Interfaces;

namespace JoyleeBook.UserService.Api.Services;

public sealed class UserProfileService(
    IUserProfileRepository profiles,
    TimeProvider timeProvider) : IUserProfileService
{
    /// <summary>
    /// Chỉ đọc: người dùng chưa lưu hồ sơ nhận các trường trống, không tạo bản ghi.
    /// </summary>
    public async Task<Result<ProfileResponse>> GetAsync(CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetByUserIdAsync(currentUser.Id, cancellationToken);
        return Result<ProfileResponse>.Success(ToResponse(profile ?? new UserProfile { UserId = currentUser.Id }, currentUser));
    }

    /// <summary>
    /// Lần lưu đầu tiên chèn thẳng hồ sơ đầy đủ; service không gọi API khác.
    /// </summary>
    public async Task<Result<ProfileResponse>> UpdateAsync(
        CurrentUser currentUser,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var profile = await profiles.GetByUserIdAsync(currentUser.Id, cancellationToken);
        if (profile is null)
        {
            profile = new UserProfile { UserId = currentUser.Id, CreatedAtUtc = now };
            Apply(profile, request, now);
            if (await profiles.TryAddAsync(profile, cancellationToken))
            {
                return Result<ProfileResponse>.Success(ToResponse(profile, currentUser));
            }

            // Một request đồng thời đã tạo hồ sơ trước; cập nhật bản ghi đó.
            profile = await profiles.GetByUserIdAsync(currentUser.Id, cancellationToken);
            if (profile is null)
            {
                return Result<ProfileResponse>.Failure(Error.Failure("Profile.SaveFailed", "Không thể lưu hồ sơ."));
            }
        }

        Apply(profile, request, now);
        await profiles.SaveChangesAsync(cancellationToken);
        return Result<ProfileResponse>.Success(ToResponse(profile, currentUser));
    }

    private static void Apply(UserProfile profile, UpdateProfileRequest request, DateTimeOffset now)
    {
        profile.DisplayName = Clean(request.DisplayName);
        profile.Bio = Clean(request.Bio);
        profile.AvatarUrl = Clean(request.AvatarUrl);
        profile.Email = Clean(request.Email);
        profile.UpdatedAtUtc = now;
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    // Username và role lấy từ token hiện tại vì Authentication là nguồn của hai giá trị này.
    private static ProfileResponse ToResponse(UserProfile profile, CurrentUser currentUser) => new(
        profile.UserId,
        currentUser.Username,
        currentUser.Role,
        profile.DisplayName,
        profile.Bio,
        profile.AvatarUrl,
        profile.Email,
        profile.UpdatedAtUtc);
}
