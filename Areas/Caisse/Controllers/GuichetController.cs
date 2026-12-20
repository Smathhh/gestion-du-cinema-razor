using System.Security.Claims;
using CineManager.dtos;
using CineManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineManager.Areas.Caisse.controller;

[Area("Caisse")]
[Authorize(Roles = "Caissier,Administrateur")]

public class GuichetController : Controller
{
    private readonly ICashierService _cashierService;

    public GuichetController(ICashierService cashierService)
    {
        _cashierService = cashierService;
    }

    public async Task<IActionResult> Index()
    {
        var seances = await _cashierService.GetSeancesDuJourAsync();
        return View(seances);
    }

    public IActionResult SeatMap(int seanceId)
    {
        var vm = new VenteGuichetVm { SeanceId = seanceId };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Vendre(VenteGuichetVm vm)
    {
        var caissierId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "guichet";
        var resultat = await _cashierService.VendreAsync(vm, caissierId);

        if (!resultat.Succes)
        {
            ModelState.AddModelError(string.Empty, resultat.MessageErreur ?? "Vente impossible.");
            return View("SeatMap", vm);
        }

        return RedirectToAction(nameof(Recap), new { reservationId = resultat.ReservationId });
    }

    public IActionResult Recap(int reservationId)
    {
        ViewBag.ReservationId = reservationId;
        return View();
    }
}
