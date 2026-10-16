using JoyleeBook.UserService.Api.Entities;

namespace JoyleeBook.UserService.Api.Repositories.Interfaces;

public interface IUserProfileRepository
{
    /// <summary>Trả về hồ sơ đang được theo dõi để có thể cập nhật.</summary>
    Task<UserProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Thêm hồ sơ; trả về false nếu một request đồng thời đã tạo hồ sơ cùng UserId.</summary>
    Task<bool> TryAddAsync(UserProfile profile, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
