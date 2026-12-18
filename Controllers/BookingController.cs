using CineManager.dtos;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Mvc;

namespace CineManager.Controllers;

public class BookingController : Controller
{
    private readonly ISeatService _seatService;

    public BookingController(ISeatService seatService)
    {
        _seatService = seatService;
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
    public async Task<IActionResult> Checkout(int seanceId, List<int> siegeIds)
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

        foreach (var siegeId in distinctIds)
        {
            var disponible = await _seatService.EstSiegeDisponibleAsync(seanceId, siegeId);
            if (!disponible)
            {
                TempData["BookingError"] = "Un ou plusieurs sièges sélectionnés ne sont plus disponibles.";
                return RedirectToAction(nameof(SeatMap), new { seanceId });
            }
        }

        var selection = seatMap.Sieges.Where(s => distinctIds.Contains(s.Id)).ToList();
        var total = selection.Sum(s => s.Prix);

        TempData["BookingSummary"] = $"{selection.Count} siège(s) sélectionné(s) — Total : {total:0.00} MAD";
        return RedirectToAction(nameof(SeatMap), new { seanceId });
    }
}