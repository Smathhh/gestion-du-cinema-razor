using CineManager.dtos;

namespace CineManager.Models.ViewModels;

public sealed class FilmDetailsVm
{
    public FilmDetailsDto Film { get; init; } = new();
    public DateTime? DateSelectionnee { get; init; }
    public Dictionary<DateOnly, List<SeanceSlotDto>> SeancesParJour { get; init; } = new();
}