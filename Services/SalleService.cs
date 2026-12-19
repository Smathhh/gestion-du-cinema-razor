using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Services;
using System;
using Microsoft.EntityFrameworkCore;
namespace CineManager.Services;
public interface ISalleService
{
Task<List<Salle>> ListAsync();
Task<Salle?> GetAsync(int id);
Task CreerAsync(Salle salle);
Task<(bool ok, string? erreur)> SupprimerAsync(int id);
}
public class SalleService : ISalleService
{
    private readonly ApplicationDbContext _db;
    public SalleService(ApplicationDbContext db) => _db = db;
    public static List<Siege> GenererSieges(Salle s)
    {
        var liste = new List<Siege>();
        for (int r = 0; r < s.NombreRangees; r++)
            for (int n = 1; n <= s.SiegesParRangee; n++)
                liste.Add(new Siege
                {
                    Rangee = ((char)('A' + r)).ToString(),
                    Numero = n,
                    EstVIP = s.Type == TypeSalle.VIP
                });
        return liste;
    }

    public Task<List<Salle>> ListAsync() =>
 _db.Salles.AsNoTracking().OrderBy(s => s.Nom).ToListAsync();
    public Task<Salle?> GetAsync(int id) => _db.Salles.FirstOrDefaultAsync(s => s.Id == id);
    public async Task CreerAsync(Salle salle)
    {
        salle.Sieges = GenererSieges(salle);
        _db.Salles.Add(salle);
        await _db.SaveChangesAsync();
    }
    public async Task<(bool ok, string? erreur)> SupprimerAsync(int id)
    {
        var salle = await _db.Salles.FindAsync(id);
        if (salle is null) return (false, "Salle introuvable.");
        // Règle métier : impossible de supprimer si des séances futures existent
        bool aSeancesFutures = await _db.Seances
        .AnyAsync(s => s.SalleId == id && s.DateHeureFin > DateTime.Now && !s.EstAnnulee);
        if (aSeancesFutures) return (false, "Cette salle a des séances programmées.");
        bool aHistorique = await _db.Seances.AnyAsync(s => s.SalleId == id);
        if (aHistorique) return (false, "Salle utilisée dans l'historique : suppression impossible.");
        _db.Salles.Remove(salle); // les sièges partent en cascade
        await _db.SaveChangesAsync();
        return (true, null);
    }
}

