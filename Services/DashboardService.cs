using CineManager.Data;
using CineManager.Models.DTOs;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.EntityFrameworkCore;



namespace CineManager.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;

    public DashboardService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardDto> GetResumeAsync(DateTime debut, DateTime fin)
    {
        var reservations = _db.Reservations
            .AsNoTracking()
            .Where(r => r.Statut == StatutReservation.Payee
                && r.Seance.DateHeureDebut >= debut
                && r.Seance.DateHeureDebut <= fin);

        var nbReservations = await reservations.CountAsync();
        var placesVendues = await _db.ReservationSieges
            .AsNoTracking()
            .CountAsync(rs => rs.Reservation.Statut == StatutReservation.Payee
                && rs.Seance.DateHeureDebut >= debut
                && rs.Seance.DateHeureDebut <= fin);
        var recettes = await reservations.SumAsync(r => (decimal?)r.MontantTotal) ?? 0m;

        var capacitePeriode = await _db.Seances
            .AsNoTracking()
            .Where(s => !s.EstAnnulee
                && s.DateHeureDebut >= debut
                && s.DateHeureDebut <= fin)
            .SumAsync(s => (int?)(s.Salle.NombreRangees * s.Salle.SiegesParRangee)) ?? 0;

        var taux = capacitePeriode > 0
            ? Math.Round((double)placesVendues * 100.0 / capacitePeriode, 1)
            : 0.0;

        return new DashboardDto(nbReservations, placesVendues, recettes, taux);
    }

    public async Task<List<OccupationSalleDto>> GetTauxOccupationParSalleAsync(DateTime debut, DateTime fin)
    {
        var capacitesParSalle = await _db.Seances
            .AsNoTracking()
            .Where(s => !s.EstAnnulee
                && s.DateHeureDebut >= debut
                && s.DateHeureDebut <= fin)
            .GroupBy(s => new { s.SalleId, s.Salle.Nom })
            .Select(g => new
            {
                g.Key.SalleId,
                NomSalle = g.Key.Nom,
                CapaciteTotale = g.Sum(s => s.Salle.NombreRangees * s.Salle.SiegesParRangee)
            })
            .ToListAsync();

        var ventesParSalle = await _db.ReservationSieges
            .AsNoTracking()
            .Where(rs => rs.Reservation.Statut == StatutReservation.Payee
                && rs.Seance.DateHeureDebut >= debut
                && rs.Seance.DateHeureDebut <= fin)
            .GroupBy(rs => rs.Seance.SalleId)
            .Select(g => new
            {
                SalleId = g.Key,
                PlacesVendues = g.Count()
            })
            .ToDictionaryAsync(x => x.SalleId, x => x.PlacesVendues);

        return capacitesParSalle
            .Select(c =>
            {
                var vendues = ventesParSalle.GetValueOrDefault(c.SalleId, 0);
                var taux = c.CapaciteTotale > 0
                    ? Math.Round((double)vendues * 100.0 / c.CapaciteTotale, 1)
                    : 0.0;
                return new OccupationSalleDto(c.SalleId, c.NomSalle, c.CapaciteTotale, vendues, taux);
            })
            .OrderByDescending(x => x.TauxOccupation)
            .ToList();
    }

    public async Task<List<PointSerieDto>> GetFrequentationAsync(DateTime debut, DateTime fin)
    {
        var rows = await _db.ReservationSieges
            .AsNoTracking()
            .Where(rs => rs.Reservation.Statut == StatutReservation.Payee
                && rs.Seance.DateHeureDebut >= debut
                && rs.Seance.DateHeureDebut <= fin)
            .GroupBy(rs => rs.Seance.DateHeureDebut.Date)
            .Select(g => new
            {
                Jour = g.Key,
                Places = g.Count()
            })
            .OrderBy(x => x.Jour)
            .ToListAsync();

        return rows
            .Select(x => new PointSerieDto(x.Jour.ToString("dd/MM"), x.Places))
            .ToList();
    }

    public async Task<List<PointSerieDto>> GetRecettesAsync(DateTime debut, DateTime fin)
    {
        var rows = await _db.Reservations
            .AsNoTracking()
            .Where(r => r.Statut == StatutReservation.Payee
                && r.Seance.DateHeureDebut >= debut
                && r.Seance.DateHeureDebut <= fin)
            .GroupBy(r => r.Seance.DateHeureDebut.Date)
            .Select(g => new
            {
                Jour = g.Key,
                Montant = g.Sum(r => r.MontantTotal)
            })
            .OrderBy(x => x.Jour)
            .ToListAsync();

        return rows
            .Select(x => new PointSerieDto(x.Jour.ToString("dd/MM"), x.Montant))
            .ToList();
    }

    public async Task<List<FilmTopDto>> GetFilmsLesPlusVusAsync(int nombre, DateTime debut, DateTime fin)
    {
        var rows = await _db.Reservations
            .AsNoTracking()
            .Where(r => r.Statut == StatutReservation.Payee
                && r.Seance.DateHeureDebut >= debut
                && r.Seance.DateHeureDebut <= fin)
            .Select(r => new
            {
                r.Seance.FilmId,
                r.Seance.Film.Titre,
                Places = r.Sieges.Count,
                r.MontantTotal
            })
            .ToListAsync();

        return rows
            .GroupBy(r => new { r.FilmId, r.Titre })
            .Select(g => new FilmTopDto(
                g.Key.FilmId,
                g.Key.Titre,
                g.Sum(x => x.Places),
                g.Sum(x => x.MontantTotal)
            ))
            .OrderByDescending(x => x.PlacesVendues)
            .Take(nombre)
            .ToList();
    }
}
