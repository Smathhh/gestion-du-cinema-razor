using CineManager.dtos;

namespace CineManager.Models.ViewModels;

public class FilmFilterVm
{
    public string? Keyword { get; set; }
    public string? Genre { get; set; }
    public string? AgeRating { get; set; }
    public string? Director { get; set; }
    public bool? OnlyNowShowing { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;

    public FilmFilterDto ToDto()
    {
        return new FilmFilterDto
        {
            Keyword = Keyword,
            Genre = Genre,
            AgeRating = AgeRating,
            Director = Director,
            OnlyNowShowing = OnlyNowShowing,
            Page = Page < 1 ? 1 : Page,
            PageSize = PageSize < 1 ? 12 : PageSize
        };
    }
}