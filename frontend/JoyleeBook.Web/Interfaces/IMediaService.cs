using Microsoft.AspNetCore.Components.Forms;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Media;

namespace JoyleeBook.Web.Interfaces;

public interface IMediaService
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
