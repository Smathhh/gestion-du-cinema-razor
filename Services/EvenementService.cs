using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Services;

public class EvenementService : IEvenementService
{
    private readonly ApplicationDbContext _db;

    public EvenementService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Seance>> GetEvenementsAsync()
    {
        return await _db.Seances
            .AsNoTracking()
            .Include(s => s.Film)
            .Include(s => s.Salle)
            .Where(s => s.Type == TypeSeance.Evenement && !s.EstAnnulee)
            .OrderBy(s => s.DateHeureDebut)
            .ToListAsync();
    }

    public async Task<ResultatCreation> CreerEvenementAsync(Seance seance)
    {
        if (await AConflitHoraireAsync(seance))
            return new ResultatCreation(false, null, "Conflit horaire détecté avec une autre séance dans cette salle.");

        var duree = await _db.Films
            .AsNoTracking()
            .Where(f => f.Id == seance.FilmId)
            .Select(f => (int?)f.DureeMinutes)
            .FirstOrDefaultAsync() ?? 120;

        seance.DateHeureFin = seance.DateHeureDebut.AddMinutes(duree);
        seance.Type = TypeSeance.Evenement;
        seance.EstAnnulee = false;

        _db.Seances.Add(seance);
        await _db.SaveChangesAsync();

        return new ResultatCreation(true, seance.Id);
    }

    public async Task ModifierEvenementAsync(Seance seance)
    {
        var existante = await _db.Seances.FirstOrDefaultAsync(s => s.Id == seance.Id)
            ?? throw new InvalidOperationException("Séance événement introuvable.");

        if (await AConflitHoraireAsync(seance, seance.Id))
            throw new InvalidOperationException("Conflit horaire détecté avec une autre séance dans cette salle.");

        var duree = await _db.Films
            .AsNoTracking()
            .Where(f => f.Id == seance.FilmId)
            .Select(f => (int?)f.DureeMinutes)
            .FirstOrDefaultAsync() ?? 120;

        existante.FilmId = seance.FilmId;
        existante.SalleId = seance.SalleId;
        existante.DateHeureDebut = seance.DateHeureDebut;
        existante.DateHeureFin = seance.DateHeureDebut.AddMinutes(duree);
        existante.Type = TypeSeance.Evenement;

        await _db.SaveChangesAsync();
    }

    public async Task AnnulerEvenementAsync(int seanceId)
    {
        var seance = await _db.Seances.FirstOrDefaultAsync(s => s.Id == seanceId);
        if (seance is null) return;

        seance.EstAnnulee = true;
        await _db.SaveChangesAsync();
    }

    private async Task<bool> AConflitHoraireAsync(Seance candidate, int? ignoreSeanceId = null)
    {
        var dureeCandidate = await _db.Films
            .AsNoTracking()
            .Where(f => f.Id == candidate.FilmId)
            .Select(f => (int?)f.DureeMinutes)
            .FirstOrDefaultAsync() ?? 120;

        var debutCandidate = candidate.DateHeureDebut;
        var finCandidate = debutCandidate.AddMinutes(dureeCandidate);

        var seancesSalle = await _db.Seances
            .AsNoTracking()
            .Include(s => s.Film)
            .Where(s => s.SalleId == candidate.SalleId
                && !s.EstAnnulee
                && (!ignoreSeanceId.HasValue || s.Id != ignoreSeanceId.Value))
            .ToListAsync();

        return seancesSalle.Any(s =>
        {
            var duree = s.Film?.DureeMinutes ?? 120;
            var debut = s.DateHeureDebut;
            var fin = debut.AddMinutes(duree);
            return debutCandidate < fin && finCandidate > debut;
        });
    }
}
