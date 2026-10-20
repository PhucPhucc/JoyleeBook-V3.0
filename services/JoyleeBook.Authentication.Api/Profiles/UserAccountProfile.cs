using AutoMapper;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;

namespace JoyleeBook.Authentication.Api.Profiles;

public class UserAccountProfile : Profile
{
    public UserAccountProfile()
    {
        CreateMap<UserAccount, UserResponse>();
        CreateMap<UserAccount, UserSummaryResponse>();
        CreateMap<UserAccount, AccountResponse>();
        // Dùng qua ProjectTo để OData vẫn dịch $filter/$orderby thành SQL.
        CreateMap<UserAccount, UserQueryItem>();
        CreateMap<UserAccountStats, UserStatsResponse>();
    }
}
