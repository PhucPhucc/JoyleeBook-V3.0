using AutoMapper;
using JoyleeBook.StoryService.Api.DTOs.Story;
using JoyleeBook.StoryService.Api.Entities;

namespace JoyleeBook.StoryService.Api.Mapper;

public class StoryProfile : Profile
{
    public StoryProfile()
    {
        CreateMap<Story, CreateStoryDTO>();
        CreateMap<ResponseStoryDTO, Story>();

        CreateMap<CreateStoryDTO, Story>();
        CreateMap<Story, CreateStoryDTO>();

        CreateMap<UpdateStoryDTO, Story>();
        CreateMap<Story, UpdateStoryDTO>();
    }

}
