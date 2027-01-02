using CineManager.Data;
using CineManager.Models.DTOs;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Services;

public class AffluencePredictionService : IAffluencePredictionService
{
    private readonly ApplicationDbContext _db;

    public AffluencePredictionService(ApplicationDbContext db) => _db = db;

    public NiveauAffluence Classer(double tauxPrevu) => tauxPrevu switch
    {
        >= 70 => NiveauAffluence.Fort,
        >= 35 => NiveauAffluence.Moyen,
        _ => NiveauAffluence.Faible
    };

    public async Task<HistoriqueVentes> ChargerHistoriqueAsync(string genre, DayOfWeek jour, int tranche)
    {
        var seances = await _db.Seances
            .AsNoTracking()
            .Where(s => s.Film.Genre == genre
                     && s.DateHeureDebut.DayOfWeek == jour
                     && (s.DateHeureDebut.Hour / 6) == tranche
                     && s.Salle.NombreRangees > 0 && s.Salle.SiegesParRangee > 0)
            .Select(s => new
            {
                s.Id,
                Capacite = s.Salle.NombreRangees * s.Salle.SiegesParRangee
            })
            .ToListAsync();

        if (seances.Count < 3)
            return new HistoriqueVentes(seances.Count, 0, false);

        var seanceIds = seances.Select(s => s.Id).ToList();

        var venduesParSeance = await _db.ReservationSieges
            .AsNoTracking()
            .Where(rs => seanceIds.Contains(rs.SeanceId))
            .GroupBy(rs => rs.SeanceId)
            .Select(g => new { SeanceId = g.Key, Vendues = g.Count() })
            .ToDictionaryAsync(x => x.SeanceId, x => x.Vendues);

        var tauxMoyen = seances.Average(s =>
        {
            var vendues = venduesParSeance.GetValueOrDefault(s.Id, 0);
            return Math.Clamp((double)vendues / s.Capacite * 100.0, 0, 100);
        });

        return new HistoriqueVentes(seances.Count, Math.Round(tauxMoyen, 1), true);
    }

    public async Task<PredictionAffluence> PredireAsync(int filmId, int salleId, DateTime debut)
    {
        var film = await _db.Films.AsNoTracking().FirstOrDefaultAsync(f => f.Id == filmId);
        var salle = await _db.Salles.AsNoTracking().FirstOrDefaultAsync(s => s.Id == salleId);
        if (film is null)
            return new PredictionAffluence(NiveauAffluence.Faible, 0, 0, "Film introuvable");

        var tranche = debut.Hour / 6;
        var hist = await ChargerHistoriqueAsync(film.Genre ?? string.Empty, debut.DayOfWeek, tranche);
        if (hist.DonneesSuffisantes)
            return new PredictionAffluence(Classer(hist.TauxMoyen), hist.TauxMoyen, hist.Echantillons, "Basé sur l'historique réel");

        // Heuristique IA de secours lorsque l'historique est insuffisant (< 3 séances)
        double score = 38.0;
        if (debut.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday or DayOfWeek.Sunday) score += 24.0;
        if (debut.Hour is >= 18 and <= 22) score += 18.0;
        else if (debut.Hour is >= 14 and < 18) score += 8.0;

        if (salle?.Type == TypeSalle.VIP) score += 8.0;
        else if (salle?.Type == TypeSalle.Salle3D) score += 5.0;

        var genreLower = (film.Genre ?? "").ToLowerInvariant();
        if (genreLower.Contains("action") || genreLower.Contains("science") || genreLower.Contains("animation"))
            score += 10.0;

        score = Math.Clamp(Math.Round(score, 1), 15.0, 92.0);
        return new PredictionAffluence(Classer(score), score, hist.Echantillons, "Estimation heuristique IA");
    }
}
