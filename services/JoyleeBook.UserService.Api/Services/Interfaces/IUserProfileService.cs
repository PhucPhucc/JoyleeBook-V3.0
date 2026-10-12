using JoyleeBook.UserService.Api.Authentication;
using JoyleeBook.UserService.Api.Common;
using JoyleeBook.UserService.Api.DTOs.Requests;
using JoyleeBook.UserService.Api.DTOs.Responses;

namespace JoyleeBook.UserService.Api.Services.Interfaces;

public interface IUserProfileService
{
    Task<Result<ProfileResponse>> GetAsync(CurrentUser currentUser, CancellationToken cancellationToken);

    Task<Result<ProfileResponse>> UpdateAsync(
        CurrentUser currentUser,
        UpdateProfileRequest request,
        CancellationToken cancellationToken);
}
