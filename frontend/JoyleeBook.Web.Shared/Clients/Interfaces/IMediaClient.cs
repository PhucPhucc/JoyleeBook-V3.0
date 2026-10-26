using Microsoft.AspNetCore.Components.Forms;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Media;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface IMediaClient
{
    /// <summary>Tải ảnh bìa truyện lên qua Media API</summary>
    Task<ApiResponse<UploadMediaResponse>> UploadCoverAsync(
        IBrowserFile file,
        CancellationToken cancellationToken = default);

    /// <summary>Tải ảnh đại diện người dùng lên qua Media API</summary>
    Task<ApiResponse<UploadMediaResponse>> UploadAvatarAsync(
        IBrowserFile file,
        CancellationToken cancellationToken = default);
}
