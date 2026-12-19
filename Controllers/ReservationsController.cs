using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Models.Enums;
using CineManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CineManager.Controllers;

[Authorize]
public class ReservationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReservationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var now = DateTime.UtcNow;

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
            var peutAnnuler = r.Statut == StatutReservation.Payee
                              && r.Seance.DateHeureDebut > now.AddHours(2);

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

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var now = DateTime.UtcNow;

        await using var tx = await _context.Database.BeginTransactionAsync();

        var reservation = await _context.Reservations
            .Include(r => r.Seance)
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

        if (reservation is null)
            return NotFound();

        if (reservation.Statut == StatutReservation.Annulee)
        {
            TempData["ReservationError"] = "Cette réservation est déjà annulée.";
            return RedirectToAction(nameof(Index));
        }

        if (reservation.Seance.DateHeureDebut <= now.AddHours(2))
        {
            TempData["ReservationError"] = "L'annulation est impossible à moins de 2 heures de la séance.";
            return RedirectToAction(nameof(Index));
        }

        reservation.Statut = StatutReservation.Annulee;
        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["ReservationSuccess"] = $"Réservation #{reservation.Id} annulée ; les sièges sont de nouveau disponibles.";
        return RedirectToAction(nameof(Index));
    }
}