using CineManager.Data;
using CineManager.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Services;

public interface ITarifService
{
    Task<decimal> GetPrixAsync(Seance s);
}

public class TarifService : ITarifService
{
    private readonly ApplicationDbContext _db;
    public TarifService(ApplicationDbContext db) => _db = db;

    // s.Salle doit être chargée avec Include(s => s.Salle)
    public async Task<decimal> GetPrixAsync(Seance s) =>
        await _db.Tarifs
            .Where(t => t.TypeSalle == s.Salle.Type && t.TypeSeance == s.Type)
            .Select(t => t.Prix)
            .FirstOrDefaultAsync();
}