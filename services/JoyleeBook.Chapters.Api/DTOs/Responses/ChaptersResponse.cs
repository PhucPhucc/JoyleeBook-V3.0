using JoyleeBook.Chapters.Api.Entities;

namespace JoyleeBook.Chapters.Api.DTOs.Responses;

public sealed record ChaptersResponse(
    Guid Id,
    Guid SeriesId,
    int Order,
    string Title,
    string Content,
    ChapterStatus Status,
    DateTime IsPublish,
    DateTime IsDeleted,
    DateTime CreatedAt,
    DateTime UpdatedAt);
