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
                     && s.Salle.Capacite > 0)
            .Select(s => new
            {
                s.Id,
                Capacite = s.Salle.Capacite
            })
            .ToListAsync();

        if (seances.Count < 3)
            return new HistoriqueVentes(seances.Count, 0, false);

        var seanceIds = seances.Select(s => s.Id).ToList();

        var venduesParSeance = await _db.Reservations
            .AsNoTracking()
            .Where(r => seanceIds.Contains(r.SeanceId)
                     && r.Statut == StatutReservation.Payee)
            .GroupBy(r => r.SeanceId)
            .Select(g => new
            {
                SeanceId = g.Key,
                Vendues = g.Count() // ou g.Sum(r => r.Tickets.Count) selon ton modèle
            })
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
        if (film is null)
            return new PredictionAffluence(NiveauAffluence.Faible, 0, 0, "donnees insuffisantes");

        var tranche = debut.Hour / 6;
        var hist = await ChargerHistoriqueAsync(film.Genre ?? string.Empty, debut.DayOfWeek, tranche);
        if (!hist.DonneesSuffisantes)
            return new PredictionAffluence(NiveauAffluence.Faible, 0, hist.Echantillons, "donnees insuffisantes");

        return new PredictionAffluence(Classer(hist.TauxMoyen), hist.TauxMoyen, hist.Echantillons);
    }
}
