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


    public async Task<IEnumerable<Story>> GetAllStoriesAsync()
    {
        return await _context.Stories.ToListAsync();

    }

    public async Task<Story?> GetStoryByIdAsync(Guid id)
    {
        return await _context.Stories.FirstOrDefaultAsync(s => s.Id == id);
    }

    public Task<Story> CreateStoryAsync(Story story)
    {
        throw new NotImplementedException();
    }

    public Task<Story?> UpdateStoryAsync(Guid id, Story story)
    {
        throw new NotImplementedException();
    }

    public Task<bool> DeleteStoryAsync(Story story)
    {
        throw new NotImplementedException();
    }
}
