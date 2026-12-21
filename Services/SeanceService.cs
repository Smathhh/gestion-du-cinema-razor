using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using System;
using static System.Runtime.InteropServices.JavaScript.JSType;
namespace CineManager.Services;
public interface ISeanceService
{
    Task<(bool ok, string? erreur)> CreerAsync(SeanceFormVm vm);
    Task<(bool ok, string? erreur)> ModifierAsync(SeanceFormVm vm);
    Task<(bool ok, string? erreur)> AnnulerAsync(int id);
}
public class SeanceService : ISeanceService
{
    private const int MargeMinutes = 20;
    private readonly ApplicationDbContext _db;
    public SeanceService(ApplicationDbContext db) => _db = db;
    public async Task<(bool ok, string? erreur)> CreerAsync(SeanceFormVm vm)
    {
        var (erreur, film) = await ValiderAsync(vm);
        if (erreur != null) return (false, erreur);
        var seance = new Seance
        {
            FilmId = vm.FilmId,
            SalleId = vm.SalleId,
            DateHeureDebut = vm.DateHeureDebut,
            DateHeureFin = vm.DateHeureDebut.AddMinutes(film!.DureeMinutes + MargeMinutes),
            Type = vm.Type
        };
        _db.Seances.Add(seance);
        await _db.SaveChangesAsync();
        return (true, null);
    }
    public async Task<(bool ok, string? erreur)> ModifierAsync(SeanceFormVm vm)
    {
      var seance = await _db.Seances.FindAsync(vm.Id);
         if (seance is null) return (false, "Séance introuvable.");
             bool aDesReservations = await _db.ReservationSieges.AnyAsync(rs => rs.SeanceId == vm.Id);
           if (aDesReservations && (seance.SalleId != vm.SalleId || seance.DateHeureDebut != vm.DateHeureDebut))
            return (false, "Des billets sont déjà vendus : modification de salle/horaire impossible.");

var(erreur, film) = await ValiderAsync(vm);
if (erreur != null) return (false, erreur);
seance.FilmId = vm.FilmId;
seance.SalleId = vm.SalleId;
seance.DateHeureDebut = vm.DateHeureDebut;
seance.DateHeureFin = vm.DateHeureDebut.AddMinutes(film!.DureeMinutes + MargeMinutes);
seance.Type = vm.Type;
await _db.SaveChangesAsync();
return (true, null);
}
public async Task<(bool ok, string? erreur)> AnnulerAsync(int id)
    {
        var s = await _db.Seances.FindAsync(id);
        if (s is null) return (false, "Séance introuvable.");
        s.EstAnnulee = true;
        await _db.SaveChangesAsync();
        return (true, null);
    }
    // ---------- Validation + détection de conflit ----------
    private async Task<(string? erreur, Film? film)> ValiderAsync(SeanceFormVm vm)
    {
        var film = await _db.Films.FindAsync(vm.FilmId);
        if (film is null) return ("Film introuvable.", null);
        if (!await _db.Salles.AnyAsync(s => s.Id == vm.SalleId)) return ("Salle introuvable.", null);
        if (vm.DateHeureDebut <= DateTime.Now && vm.Id == 0)
            return ("La séance doit être programmée dans le futur.", null);
        var debut = vm.DateHeureDebut;
        var fin = debut.AddMinutes(film.DureeMinutes + MargeMinutes);
        var conflit = await _db.Seances
        .Include(s => s.Film)
        .Where(s => s.SalleId == vm.SalleId
        && s.Id != vm.Id // on s'exclut soi-même en modification
        && !s.EstAnnulee
        && debut < s.DateHeureFin // condition de chevauchement
        && fin > s.DateHeureDebut)
        .FirstOrDefaultAsync();
        if (conflit != null)
            return ($"Conflit : la salle est déjà occupée par « {conflit.Film.Titre} » " +
            $"de {conflit.DateHeureDebut:HH:mm} à {conflit.DateHeureFin:HH:mm}.", null);
        return (null, film);
    }
}
