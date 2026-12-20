namespace CineManager.dtos;

public enum StatutValidation
{
    Valide,
    DejaUtilise,
    Inconnu,
    SeanceNonConcernee,
    Annule
}

public class ValidationRequestDto
{
    public string? Reference { get; set; }
    public int? BilletId { get; set; }
    public int? SeanceId { get; set; }
}

public record TicketDto(
    int BilletId,
    string Reference,
    string ClientNom,
    string FilmTitre,
    string SalleNom,
    DateTime DateHeureDebut,
    bool EstValide,
    DateTime? DateValidation);

public record ResultatValidation(
    StatutValidation Statut,
    string Message,
    TicketDto? Ticket = null);
