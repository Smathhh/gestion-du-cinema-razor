namespace CineManager.Models.DTOs;

public class TicketDto
{
    public int BilletId { get; set; }
    public int ReservationId { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string FilmTitre { get; set; } = string.Empty;
    public DateTime DateSeance { get; set; }
    public string SalleNom { get; set; } = string.Empty;
    public string SiegeCode { get; set; } = string.Empty;
    public decimal Prix { get; set; }
    public string QrDataUri { get; set; } = string.Empty;
}

