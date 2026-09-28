using AutoMapper;
using JoyleeBook.Chapters.Api.DTOs.Response;
using JoyleeBook.Chapters.Api.Entities;

namespace JoyleeBook.Chapters.Api.Profiles;

public class ChapterProfile : Profile
{
    public ChapterProfile()
    {
        CreateMap<Chapter, ChapterSummaryResponse>();
    }
}
