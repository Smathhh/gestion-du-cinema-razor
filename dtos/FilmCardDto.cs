namespace CineManager.dtos;

public class FilmCardDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Genre { get; set; }
    public string? Director { get; set; }
    public string? AgeRating { get; set; }
    public int DurationMinutes { get; set; }
    public string? PosterUrl { get; set; }
    public bool IsNowShowing { get; set; }
}