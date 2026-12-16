using CineManager.dtos;

namespace CineManager.Models.ViewModels;

public class FilmCardVm
{
    public int Id { get; set; }
    public string Titre { get; set; } = string.Empty;
    public string? Genre { get; set; }
    public string? Realisateur { get; set; }
    public string? ClassificationAge { get; set; }
    public int DureeMinutes { get; set; }
    public string? AfficheUrl { get; set; }
    public bool EstALAffiche { get; set; }

    public static FilmCardVm FromDto(FilmCardDto dto)
    {
        return new FilmCardVm
        {
            Id = dto.Id,
            Titre = dto.Title,
            Genre = dto.Genre,
            Realisateur = dto.Director,
            ClassificationAge = dto.AgeRating,
            DureeMinutes = dto.DurationMinutes,
            AfficheUrl = dto.PosterUrl,
            EstALAffiche = dto.IsNowShowing
        };
    }
}