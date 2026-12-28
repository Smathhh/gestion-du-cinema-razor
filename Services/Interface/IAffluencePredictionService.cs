using CineManager.Models.DTOs;

namespace CineManager.Services.Interface;

public interface IAffluencePredictionService
{
    Task<PredictionAffluence> PredireAsync(int filmId, int salleId, DateTime debut);
    Task<HistoriqueVentes> ChargerHistoriqueAsync(string genre, DayOfWeek jour, int tranche);
    NiveauAffluence Classer(double tauxPrevu);
}
