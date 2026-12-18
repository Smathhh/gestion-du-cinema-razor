namespace CineManager.dtos;

public sealed class SeanceSlotDto
{
    public int Id { get; init; }
    public DateTime DateDebut { get; init; }
    public DateTime DateFin { get; init; }
    public string SalleNom { get; init; } = string.Empty;
    public string TypeSalle { get; init; } = string.Empty;
    public string TypeSeance { get; init; } = string.Empty;
    public bool EstEvenement { get; init; }
    public decimal Prix { get; init; }
}