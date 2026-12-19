namespace CineManager.Models.ViewModels;

public sealed class ReservationResumeDto
{
    public int Id { get; init; }
    public string ReferenceBillet { get; init; } = string.Empty;
    public string FilmTitre { get; init; } = string.Empty;
    public string SalleNom { get; init; } = string.Empty;
    public DateTime DateSeance { get; init; }
    public List<string> Sieges { get; init; } = [];
    public decimal MontantTotal { get; init; }
    public string Statut { get; init; } = string.Empty;
    public bool PeutAnnuler { get; init; }
}

public sealed class MesReservationsVm
{
    public List<ReservationResumeDto> AVenir { get; init; } = [];
    public List<ReservationResumeDto> PasseesOuAnnulees { get; init; } = [];
}