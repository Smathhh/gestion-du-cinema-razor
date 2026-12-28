namespace CineManager.Models.DTOs;

public enum NiveauAffluence
{
    Faible,
    Moyen,
    Fort
}

public record SynopsisRequestDto(string Titre, string? Genre, string? SynopsisExistant);

public record PredictionAffluence(
    NiveauAffluence Niveau,
    double TauxPrevu,
    int Echantillons,
    string? Message = null
);

public record HistoriqueVentes(
    int Echantillons,
    double TauxMoyen,
    bool DonneesSuffisantes
);
