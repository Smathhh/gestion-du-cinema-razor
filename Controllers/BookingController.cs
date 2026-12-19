using System.Security.Claims;
using CineManager.dtos;
using CineManager.Models.ViewModels;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Mvc;

namespace CineManager.Controllers;

public class BookingController : Controller
{
    private readonly ISeatService _seatService;
    private readonly IBookingService _bookingService;

    public BookingController(ISeatService seatService, IBookingService bookingService)
    {
        _seatService = seatService;
        _bookingService = bookingService;
    }

    private string GetLockUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(userId))
            return userId;

        const string sessionKey = "CineManager.GuestLockId";
        var guestId = HttpContext.Session.GetString(sessionKey);
        if (string.IsNullOrWhiteSpace(guestId))
        {
            guestId = $"guest-{Guid.NewGuid():N}";
            HttpContext.Session.SetString(sessionKey, guestId);
        }
        return guestId;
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

        var distinctIds = siegeIds.Distinct().ToList();
        var seatMap = await _seatService.GetSeatMapAsync(seanceId);

        if (distinctIds.Count > seatMap.MaxSiegesParReservation)
        {
            TempData["BookingError"] = $"Vous pouvez sélectionner au maximum {seatMap.MaxSiegesParReservation} sièges.";
            return RedirectToAction(nameof(SeatMap), new { seanceId });
        }

        var lockUserId = GetLockUserId();
        var (lockOk, lockError, expireLe) = await _bookingService.VerrouillerSiegesAsync(
            seanceId, distinctIds, lockUserId, dureeMinutes: 10);

        if (!lockOk)
        {
            TempData["BookingError"] = lockError ?? "Impossible de verrouiller les sièges sélectionnés.";
            return RedirectToAction(nameof(SeatMap), new { seanceId });
        }

        var selection = seatMap.Sieges.Where(s => distinctIds.Contains(s.Id)).ToList();
        var sousTotal = selection.Sum(s => s.Prix);
        var remise = (!string.IsNullOrWhiteSpace(codePromo) && codePromo.Trim().Equals("EMSI10", StringComparison.OrdinalIgnoreCase))
            ? Math.Round(sousTotal * 0.10m, 2)
            : 0m;

        var remainingMinutes = expireLe.HasValue
            ? Math.Max(1, (int)Math.Ceiling((expireLe.Value - DateTime.UtcNow).TotalMinutes))
            : 10;

        var vm = new CheckoutVm
        {
            SeatMap = seatMap,
            SiegesSelectionnes = selection,
            CodePromo = codePromo,
            SousTotal = sousTotal,
            Remise = remise,
            TotalAPayer = Math.Max(0m, sousTotal - remise),
            LockMinutesRemaining = remainingMinutes
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(CheckoutRequestDto request)
    {
        if (request.SeanceId <= 0 || request.SiegeIds.Count == 0)
        {
            TempData["BookingError"] = "Sélection invalide.";
            return RedirectToAction(nameof(SeatMap), new { seanceId = request.SeanceId });
        }

        var authUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var lockUserId = authUserId ?? GetLockUserId();

        var (ok, error, confirmation) = await _bookingService.ConfirmerReservationAsync(
            request.SeanceId,
            request.SiegeIds,
            userId: lockUserId,
            codePromo: request.CodePromo);

        if (!ok || confirmation is null)
        {
            TempData["BookingError"] = error ?? "La confirmation de réservation a échoué.";
            return RedirectToAction(nameof(SeatMap), new { seanceId = request.SeanceId });
        }

        return RedirectToAction(nameof(Confirmation), new { id = confirmation.ReservationId });
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(int id)
    {
        var authUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var lockUserId = authUserId ?? GetLockUserId();
        var isStaff = User.IsInRole("Admin") || User.IsInRole("Caissier");

        var dto = await _bookingService.GetConfirmationAsync(id, lockUserId, isStaff);
        if (dto is null)
            return NotFound();

        return View(dto);
    }
}