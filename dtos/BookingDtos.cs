namespace CineManager.dtos;

public sealed class CheckoutRequestDto
{
    public int SeanceId { get; set; }
    public List<int> SiegeIds { get; set; } = [];
    public string? CodePromo { get; set; }
    public string? CodeBonCadeau { get; set; }
}

public sealed class BookingConfirmationDto
{
    public int ReservationId { get; set; }
    public string ReferenceBillet { get; set; } = string.Empty;
    public string FilmTitre { get; set; } = string.Empty;
    public string SalleNom { get; set; } = string.Empty;
    public DateTime DateSeance { get; set; }
    public DateTime DateReservation { get; set; }
    public List<string> SiegesLabels { get; set; } = [];
    public decimal MontantTotal { get; set; }
    public decimal MontantRemise { get; set; }
    public string Statut { get; set; } = string.Empty;
}
