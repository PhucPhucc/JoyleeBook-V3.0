using AutoMapper;
using JoyleeBook.SeriesService.Api.DTOs.Requests;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using JoyleeBook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.Profiles;

public class GenreProfile : Profile
{
    public GenreProfile()
    {
        // Entity -> Response DTO
        CreateMap<Genre, GenreResponse>();

        // CreateGenreRequest -> Entity khi tạo mới
        CreateMap<CreateGenreRequest, Genre>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(_ => Guid.NewGuid()))
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description != null ? src.Description.Trim() : string.Empty))
            .ForMember(dest => dest.IsDeleted, opt => opt.MapFrom(_ => false))
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow))
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow));

        // UpdateGenreRequest -> Entity khi cập nhật
        CreateMap<UpdateGenreRequest, Genre>()
            .ForMember(dest => dest.Name, opt => opt.MapFrom(src => src.Name.Trim()))
            .ForMember(dest => dest.Description, opt => opt.MapFrom(src => src.Description != null ? src.Description.Trim() : string.Empty))
            .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(_ => DateTime.UtcNow));
    }
}
