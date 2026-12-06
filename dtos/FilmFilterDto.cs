namespace CineManager.dtos;

public class FilmFilterDto
{
    public string? Keyword { get; set; }
    public string? Genre { get; set; }
    public string? AgeRating { get; set; }
    public string? Director { get; set; }
    public bool? OnlyNowShowing { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}