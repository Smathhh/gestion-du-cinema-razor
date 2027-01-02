using System.Security.Claims;
using CineManager.Data;
using CineManager.dtos;
using CineManager.Models.Entities;
using CineManager.Models.ViewModels;
using CineManager.Services;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Controllers;

public class BookingController : Controller
{
    private readonly ISeatService _seatService;
    private readonly IBookingService _bookingService;
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly ITicketMailer _mailer;

    public BookingController(
        ISeatService seatService,
        IBookingService bookingService,
        ApplicationDbContext db,
        IAuditService audit,
        ITicketMailer mailer)
    {
        _seatService = seatService;
        _bookingService = bookingService;
        _db = db;
        _audit = audit;
        _mailer = mailer;
    }

    [HttpGet]
    public async Task<IActionResult> SeatMap(int seanceId)
    {
        if (seanceId <= 0)
            return BadRequest();

        var seatMap = await _seatService.GetSeatMapAsync(seanceId);
        if (seatMap.Sieges.Count == 0 && string.IsNullOrWhiteSpace(seatMap.FilmTitre))
            return NotFound();

        return View(seatMap);
    }

    [HttpGet]
    public async Task<IActionResult> SeatMapJson(int seanceId)
    {
        if (seanceId <= 0)
            return BadRequest();

        var seatMap = await _seatService.GetSeatMapAsync(seanceId);
        return Ok(seatMap);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(int seanceId, List<int> siegeIds, string? codePromo = null)
    {
        if (seanceId <= 0 || siegeIds is null || siegeIds.Count == 0)
        {
            TempData["BookingError"] = "Veuillez sélectionner au moins un siège.";
            return RedirectToAction(nameof(SeatMap), new { seanceId });
        }

        if (User.Identity?.IsAuthenticated != true)
        {
            var resumeUrl = Url.Action(nameof(ResumeCheckout), "Booking", new
            {
                seanceId,
                siegeIds = string.Join(",", siegeIds.Distinct()),
                codePromo
            });
            return RedirectToAction("Login", "Account", new { returnUrl = resumeUrl });
        }

        return await BuildCheckoutResultAsync(seanceId, siegeIds, codePromo);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> ResumeCheckout(int seanceId, string? siegeIds, string? codePromo = null)
    {
        if (seanceId <= 0)
            return RedirectToAction("Index", "Films");

        var parsedIds = (siegeIds ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var id) ? id : 0)
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        if (parsedIds.Count == 0)
        {
            TempData["BookingError"] = "Veuillez sélectionner au moins un siège.";
            return RedirectToAction(nameof(SeatMap), new { seanceId });
        }

        return await BuildCheckoutResultAsync(seanceId, parsedIds, codePromo);
    }

    private async Task<IActionResult> BuildCheckoutResultAsync(int seanceId, List<int> siegeIds, string? codePromo)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var seance = await _db.Seances.AsNoTracking().FirstOrDefaultAsync(s => s.Id == seanceId);
        if (seance is null || seance.EstAnnulee)
        {
            TempData["BookingError"] = "Séance introuvable ou annulée.";
            return RedirectToAction(nameof(SeatMap), new { seanceId });
        }

        // BF25 : séance événement réservée aux membres fidélité
        if (seance.Type == TypeSeance.Evenement)
        {
            var hasCard = await _db.CartesFidelite.AsNoTracking().AnyAsync(c => c.UserId == userId);
            if (!hasCard)
            {
                TempData["BookingError"] = "Cette séance événement est réservée aux titulaires d'une carte de fidélité. Activez-la gratuitement dans votre espace client.";
                return RedirectToAction(nameof(SeatMap), new { seanceId });
            }
        }

        var distinctIds = siegeIds.Distinct().ToList();
        var seatMap = await _seatService.GetSeatMapAsync(seanceId);

        if (distinctIds.Count > seatMap.MaxSiegesParReservation)
        {
            TempData["BookingError"] = $"Vous pouvez sélectionner au maximum {seatMap.MaxSiegesParReservation} sièges.";
            return RedirectToAction(nameof(SeatMap), new { seanceId });
        }

        var (lockOk, lockError, expireLe) = await _bookingService.VerrouillerSiegesAsync(
            seanceId, distinctIds, userId, dureeMinutes: 10);

        if (!lockOk)
        {
            TempData["BookingError"] = lockError ?? "Impossible de verrouiller les sièges sélectionnés.";
            return RedirectToAction(nameof(SeatMap), new { seanceId });
        }

        var selection = seatMap.Sieges.Where(s => distinctIds.Contains(s.Id)).ToList();
        var sousTotal = selection.Sum(s => s.Prix);

        // BF24 : calcul Happy Hour automatique
        var heureSeance = seance.DateHeureDebut.TimeOfDay;
        var hh = await _db.HappyHours.AsNoTracking()
            .FirstOrDefaultAsync(h => h.EstActif && heureSeance >= h.HeureDebut && heureSeance <= h.HeureFin);
        var remiseHH = hh is not null ? Math.Round(sousTotal * (hh.PourcentageRemise / 100m), 2) : 0m;
        var labelHH = hh is not null ? $"Happy Hour ({hh.PourcentageRemise:0}% — {hh.HeureDebut:hh\\:mm} à {hh.HeureFin:hh\\:mm})" : null;

        var remainingMinutes = expireLe.HasValue
            ? Math.Max(1, (int)Math.Ceiling((expireLe.Value - DateTime.UtcNow).TotalMinutes))
            : 10;

        var vm = new CheckoutVm
        {
            SeatMap = seatMap,
            SiegesSelectionnes = selection,
            CodePromo = codePromo,
            SousTotal = sousTotal,
            Remise = remiseHH,
            RemiseHappyHour = remiseHH,
            LabelHappyHour = labelHH,
            TotalAPayer = Math.Max(0m, sousTotal - remiseHH),
            LockMinutesRemaining = remainingMinutes,
            LockExpiresAtUtc = expireLe
        };

        return View("Checkout", vm);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(CheckoutRequestDto request)
    {
        if (request.SeanceId <= 0 || request.SiegeIds.Count == 0)
        {
            TempData["BookingError"] = "Sélection invalide.";
            return RedirectToAction(nameof(SeatMap), new { seanceId = request.SeanceId });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var (ok, error, confirmation) = await _bookingService.ConfirmerReservationAsync(
            request.SeanceId,
            request.SiegeIds,
            userId: userId,
            codePromo: request.CodePromo,
            codeBonCadeau: request.CodeBonCadeau);

        if (!ok || confirmation is null)
        {
            TempData["BookingError"] = error ?? "La confirmation de réservation a échoué.";
            return RedirectToAction(nameof(SeatMap), new { seanceId = request.SeanceId });
        }

        await _audit.LogAsync("Reservation", $"Réservation #{confirmation.ReservationId} — {confirmation.MontantTotal:0.00} MAD", userId);

        // BF14 : Envoi simulé de l'e-mail de confirmation
        try
        {
            var res = await _db.Reservations
                .Include(r => r.User)
                .Include(r => r.Billet)
                .Include(r => r.Sieges).ThenInclude(rs => rs.Siege)
                .Include(r => r.Seance).ThenInclude(s => s.Film)
                .Include(r => r.Seance).ThenInclude(s => s.Salle)
                .FirstOrDefaultAsync(r => r.Id == confirmation.ReservationId);

            if (res?.Billet is not null)
                await _mailer.EnvoyerConfirmationAsync(res, new List<Billet> { res.Billet });
        }
        catch
        {
            // La réservation reste valide même si l'e-mail échoue
        }

        return RedirectToAction(nameof(Confirmation), new { id = confirmation.ReservationId });
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Confirmation(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isStaff = User.IsInRole("Administrateur") || User.IsInRole("Caissier");

        var dto = await _bookingService.GetConfirmationAsync(id, userId, isStaff);
        if (dto is null)
            return NotFound();

        return View(dto);
    }
}
