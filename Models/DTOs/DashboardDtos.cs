namespace CineManager.Models.DTOs;


public record DashboardDto(
    int NombreReservationsPayees,
    int PlacesVendues,
    decimal RecettesTotales,
    double TauxOccupationMoyen
);

public record OccupationSalleDto(
    int SalleId,
    string NomSalle,
    int CapaciteTotale,
    int PlacesVendues,
    double TauxOccupation
);

public record PointSerieDto(
    string Label,
    decimal Valeur
);

public record FilmTopDto(
    int FilmId,
    string Titre,
    int PlacesVendues,
    decimal Recettes
);
