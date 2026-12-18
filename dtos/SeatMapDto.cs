using CineManager.Models.Enums;

namespace CineManager.dtos;

public sealed class SiegeDto
{
    public int Id { get; init; }
    public string Rangee { get; init; } = string.Empty;
    public int Numero { get; init; }
    public bool EstVip { get; init; }
    public EtatSiege Etat { get; init; }
    public decimal Prix { get; init; }
}

public sealed class SeatMapDto
{
    public int SeanceId { get; init; }
    public string FilmTitre { get; init; } = string.Empty;
    public string SalleNom { get; init; } = string.Empty;
    public DateTime DateDebut { get; init; }
    public int MaxSiegesParReservation { get; init; } = 8;
    public List<SiegeDto> Sieges { get; init; } = [];
}