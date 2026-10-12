using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.Entities;

public class SeriesGenre
{
    public Guid SeriesId { get; set; }
    public Series Series { get; set; } = null!;

    public Guid GenreId { get; set; }
    public Genre Genre { get; set; } = null!;

}
