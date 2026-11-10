using AutoMapper;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.Profiles;

public class SeriesProfile : Profile
{
    public SeriesProfile()
    {
        // Entity -> Response DTO
        CreateMap<Series, SeriesResponse>()
            .ForCtorParam(nameof(SeriesResponse.Genres), opt => opt.MapFrom(src => src.Genres))
            .ForMember(dest => dest.Genres, opt => opt.MapFrom(src => src.Genres))
            .ForCtorParam(nameof(SeriesResponse.Metrics), opt => opt.MapFrom(_ => (SeriesMetricsResponse?)null))
            .ForMember(dest => dest.Metrics, opt => opt.Ignore());

        // CreateSeriesRequest -> Entity (Mapper ngược khi tạo mới)
        CreateMap<CreateSeriesRequest, Series>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(_ => Guid.NewGuid()))
            .ForMember(dest => dest.AuthorId, opt => opt.Ignore())
            .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title.Trim()))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description != null ? src.Description.Trim() : string.Empty))
            .ForMember(dest => dest.CoverImageUrl, opt => opt.MapFrom(src => src.CoverImageUrl != null ? src.CoverImageUrl.Trim() : string.Empty))
            .ForMember(dest => dest.Status, opt => opt.MapFrom(_ => StatusEnum.Ongoing))
            .ForMember(dest => dest.IsPublish, opt => opt.MapFrom(_ => false))
            .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(_ => false))
            .ForMember(dest => dest.IsLocked, opt => opt.MapFrom(_ => false))
            .ForMember(dest => dest.LockedReason, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow))
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow))
            .ForMember(dest => dest.SeriesGenres, opt => opt.Ignore());

        // UpdateSeriesRequest -> Entity (Mapper ngược khi cập nhật)
        CreateMap<UpdateSeriesRequest, Series>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.AuthorId, opt => opt.Ignore())
            .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title.Trim()))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description != null ? src.Description.Trim() : string.Empty))
            .ForMember(dest => dest.CoverImageUrl, opt => opt.MapFrom(src => src.CoverImageUrl != null ? src.CoverImageUrl.Trim() : string.Empty))
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow))
            .ForMember(dest => dest.IsDeleted, opt => opt.Ignore())
            .ForMember(dest => dest.SeriesGenres, opt => opt.Ignore())
            .ForMember(dest => dest.IsLocked, opt => opt.Ignore())
            .ForMember(dest => dest.LockedReason, opt => opt.Ignore());
    }
}
