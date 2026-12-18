namespace CineManager.dtos;

public sealed class FilmDetailsDto
{
    public int Id { get; init; }
    public string Titre { get; init; } = string.Empty;
    public string Synopsis { get; init; } = string.Empty;
    public int DureeMinutes { get; init; }
    public string Genre { get; init; } = string.Empty;
    public string Realisateur { get; init; } = string.Empty;
    public string Classification { get; init; } = string.Empty;
    public string? AfficheUrl { get; init; }
    public bool EstALAffiche { get; init; }
    public List<SeanceSlotDto> Seances { get; init; } = [];
}