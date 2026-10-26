using AutoMapper;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Profiles;

public class UserAccountProfile : Profile
{
    public UserAccountProfile()
    {
        // Entity -> Response DTO
        CreateMap<UserAccount, UserResponse>();
        CreateMap<UserAccount, UserSummaryResponse>();
        // PendingEmail lấy từ bảng token xác minh, ProfileService gán sau khi map.
        CreateMap<UserAccount, AccountResponse>()
            .ForMember(dest => dest.PendingEmail, opt => opt.Ignore());
        // Dùng qua ProjectTo để OData vẫn dịch $filter/$orderby thành SQL.
        CreateMap<UserAccount, UserQueryItem>();
        CreateMap<UserAccountStats, UserStatsResponse>();
        CreateMap<UserAccountSystemStats, SystemUserStatisticsResponse>();

        // Request -> Entity. Kiểm tra theo destination để mỗi cột của UserAccount đều được map hoặc bỏ qua có chủ đích.
        CreateMap<SignUpRequest, UserAccount>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(_ => Guid.NewGuid()))
            .ForMember(dest => dest.Username, opt => opt.MapFrom(src => src.Username.Trim()))
            .ForMember(dest => dest.NormalizedUsername, opt => opt.MapFrom(src => src.Username.Trim().ToUpperInvariant()))
            .ForMember(dest => dest.Role, opt => opt.MapFrom(_ => UserRoles.Reader))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(_ => true))
            .ForMember(dest => dest.Email, opt => opt.Ignore())
            .ForMember(dest => dest.GoogleSubject, opt => opt.Ignore())
            .IgnoreServiceManagedMembers();

        // Role đã được service kiểm tra hợp lệ trước khi map.
        CreateMap<CreateUserRequest, UserAccount>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(_ => Guid.NewGuid()))
            .ForMember(dest => dest.Username, opt => opt.MapFrom(src => src.Username.Trim()))
            .ForMember(dest => dest.NormalizedUsername, opt => opt.MapFrom(src => src.Username.Trim().ToUpperInvariant()))
            .ForMember(dest => dest.Role, opt => opt.MapFrom(src => UserRoles.Normalize(src.Role)))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(_ => true))
            .ForMember(dest => dest.Email, opt => opt.Ignore())
            .ForMember(dest => dest.GoogleSubject, opt => opt.Ignore())
            .IgnoreServiceManagedMembers();

        // Map vào entity đang được theo dõi: chỉ ghi đè username và role, giữ nguyên các cột còn lại.
        CreateMap<UpdateUserRequest, UserAccount>()
            .ForMember(dest => dest.Username, opt => opt.MapFrom(src => src.Username.Trim()))
            .ForMember(dest => dest.NormalizedUsername, opt => opt.MapFrom(src => src.Username.Trim().ToUpperInvariant()))
            .ForMember(dest => dest.Role, opt => opt.MapFrom(src => UserRoles.Normalize(src.Role)))
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.Email, opt => opt.Ignore())
            .ForMember(dest => dest.GoogleSubject, opt => opt.Ignore())
            .ForMember(dest => dest.IsActive, opt => opt.Ignore())
            .IgnoreServiceManagedMembers();

        // Username sinh từ email và phải thử nhiều lần để tránh trùng, nên service gán sau khi map.
        CreateMap<GoogleIdentity, UserAccount>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(_ => Guid.NewGuid()))
            .ForMember(dest => dest.GoogleSubject, opt => opt.MapFrom(src => src.Subject))
            .ForMember(dest => dest.Role, opt => opt.MapFrom(_ => UserRoles.Reader))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(_ => true))
            .ForMember(dest => dest.Username, opt => opt.Ignore())
            .ForMember(dest => dest.NormalizedUsername, opt => opt.Ignore())
            .IgnoreServiceManagedMembers();
    }
}

internal static class UserAccountMappingExtensions
{
    // Mật khẩu cần IPasswordHasher, thời gian cần TimeProvider; điều khoản tác giả chỉ đổi qua BecomeAuthor.
    public static IMappingExpression<TSource, UserAccount> IgnoreServiceManagedMembers<TSource>(
        this IMappingExpression<TSource, UserAccount> map) =>
        map.ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAtUtc, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAtUtc, opt => opt.Ignore())
            .ForMember(dest => dest.AuthorTermsVersion, opt => opt.Ignore())
            .ForMember(dest => dest.AuthorTermsAcceptedAtUtc, opt => opt.Ignore());
}
