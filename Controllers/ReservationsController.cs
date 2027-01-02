using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Models.ViewModels;
using CineManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CineManager.Controllers;

[Authorize]
public class ReservationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IAuditService _audit;

    public ReservationsController(ApplicationDbContext context, IAuditService audit)
    {
        _context = context;
        _audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var now = DateTime.Now;

        var aCarteFidelite = await _context.CartesFidelite
            .AsNoTracking()
            .AnyAsync(c => c.UserId == userId);

        var reservations = await _context.Reservations
            .AsNoTracking()
            .Include(r => r.Seance).ThenInclude(s => s.Film)
            .Include(r => r.Seance).ThenInclude(s => s.Salle)
            .Include(r => r.Billet)
            .Include(r => r.Sieges).ThenInclude(rs => rs.Siege)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.Seance.DateHeureDebut)
            .ToListAsync();

        var items = reservations.Select(r =>
        {
            // BF15 : annulation avant le début de la séance réservée aux titulaires d'une carte de fidélité
            var peutAnnuler = aCarteFidelite
                              && r.Statut == StatutReservation.Payee
                              && r.Seance.DateHeureDebut > now;

            return new ReservationResumeDto
            {
                Id = r.Id,
                ReferenceBillet = r.Billet?.Reference ?? string.Empty,
                FilmTitre = r.Seance.Film?.Titre ?? string.Empty,
                SalleNom = r.Seance.Salle?.Nom ?? string.Empty,
                DateSeance = r.Seance.DateHeureDebut,
                Sieges = r.Sieges
                    .OrderBy(rs => rs.Siege.Rangee)
                    .ThenBy(rs => rs.Siege.Numero)
                    .Select(rs => $"{rs.Siege.Rangee}{rs.Siege.Numero}")
                    .ToList(),
                MontantTotal = r.MontantTotal,
                Statut = r.Statut.ToString(),
                PeutAnnuler = peutAnnuler
            };
        }).ToList();

        var vm = new MesReservationsVm
        {
            AVenir = items
                .Where(i => i.Statut != StatutReservation.Annulee.ToString() && i.DateSeance >= now)
                .ToList(),
            PasseesOuAnnulees = items
                .Where(i => i.Statut == StatutReservation.Annulee.ToString() || i.DateSeance < now)
                .ToList()
        };

        ViewBag.ACarteFidelite = aCarteFidelite;
        return View("Index", vm);
    }

    [HttpGet]
    public Task<IActionResult> MesReservations() => Index();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var now = DateTime.Now;

        var aCarteFidelite = await _context.CartesFidelite
            .AsNoTracking()
            .AnyAsync(c => c.UserId == userId);

        if (!aCarteFidelite)
        {
            TempData["ReservationError"] = "L'annulation est réservée aux membres titulaires d'une carte de fidélité.";
            return RedirectToAction(nameof(Index));
        }

        await using var tx = await _context.Database.BeginTransactionAsync();

        var reservation = await _context.Reservations
            .Include(r => r.Seance)
            .Include(r => r.Sieges)
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

        if (reservation is null)
            return NotFound();

        if (reservation.Statut == StatutReservation.Annulee)
        {
            TempData["ReservationError"] = "Cette réservation est déjà annulée.";
            return RedirectToAction(nameof(Index));
        }

        if (reservation.Seance.DateHeureDebut <= now)
        {
            TempData["ReservationError"] = "Impossible d'annuler une séance déjà commencée ou passée.";
            return RedirectToAction(nameof(Index));
        }

        reservation.Statut = StatutReservation.Annulee;
        _context.ReservationSieges.RemoveRange(reservation.Sieges);
        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        await _audit.LogAsync("AnnulationReservation", $"Réservation #{reservation.Id} annulée", userId);

        TempData["ReservationSuccess"] = $"Réservation #{reservation.Id} annulée ; les sièges sont de nouveau disponibles.";
        return RedirectToAction(nameof(Index));
    }
}
