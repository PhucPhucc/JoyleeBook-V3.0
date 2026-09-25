using JoyleeBook.StoryService.Api.Data;
using JoyleeBook.StoryService.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.StoryService.Api.Repository;

public class StoryRepository : IStoryRepository
{
    private readonly StoryDbContext _context;

    public StoryRepository(StoryDbContext context)
    {
        _context = context;
    }


    public async Task<IReadOnlyList<Story>> GetAllStoriesAsync(CancellationToken cancellationToken)
    {
        return await _context.Stories
            .AsNoTracking()
            .Where(story => story.IsPublish && !story.IsDeleted)
            .ToListAsync(cancellationToken);
    }

    public async Task<Story?> GetStoryByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _context.Stories
            .AsNoTracking()
            .FirstOrDefaultAsync(
                story => story.Id == id && story.IsPublish && !story.IsDeleted,
                cancellationToken);
    }

    public Task<Story> CreateStoryAsync(Story story, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<Story?> UpdateStoryAsync(
        Guid id,
        Story story,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<bool> DeleteStoryAsync(Story story, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
