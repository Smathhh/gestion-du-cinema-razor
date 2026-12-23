using CineManager.Models.Entities;

namespace CineManager.Services.Interface;

public record ResultatCreation(bool Succes, int? SeanceId = null, string? Erreur = null);

public interface IEvenementService
{
    Task<List<Seance>> GetEvenementsAsync();
    Task<ResultatCreation> CreerEvenementAsync(Seance seance);
    Task ModifierEvenementAsync(Seance seance);
    Task AnnulerEvenementAsync(int seanceId);
}
