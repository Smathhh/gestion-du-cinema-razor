using CineManager.Models.Entities;

namespace CineManager.dtos;

public record SeanceDuJourDto(
    int SeanceId,
    string FilmTitre,
    string SalleNom,
    DateTime DateHeureDebut,
    int PlacesRestantes);

public class VenteGuichetDto
{
    public int SeanceId { get; set; }
    public List<int> SiegeIds { get; set; } = [];
    public string ModePaiement { get; set; } = "Especes";
    public string? CodePromo { get; set; }
    public string? EmailClient { get; set; }
}

public class VenteGuichetVm : VenteGuichetDto
{
    public string FilmTitre { get; set; } = string.Empty;
    public string SalleNom { get; set; } = string.Empty;
    public DateTime DateHeureDebut { get; set; }
    public decimal MontantEstime { get; set; }
}

public record ResultatVente(
    bool Succes,
    int? ReservationId,
    decimal MontantTotal,
    string? MessageErreur = null,
    List<Billet>? Billets = null);
