using System.Security.Claims;
using CineManager.dtos;
using CineManager.Services;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineManager.Areas.Caisse.controller;

[Area("Caisse")]
[Authorize(Roles = "Caissier,Administrateur")]
public class GuichetController : Controller
{
    private readonly ICashierService _cashierService;
    private readonly ISeatService _seatService;

    public GuichetController(ICashierService cashierService, ISeatService seatService)
    {
        _cashierService = cashierService;
        _seatService = seatService;
    }

    public async Task<IActionResult> Index()
    {
        var seances = await _cashierService.GetSeancesDuJourAsync();
        return View(seances);
    }

    [HttpGet]
    public async Task<IActionResult> Remplissage()
    {
        var data = await _cashierService.GetRemplissageAsync(DateTime.Today);
        return View(data);
    }

    [HttpGet]
    public async Task<IActionResult> RemplissageData()
    {
        var data = await _cashierService.GetRemplissageAsync(DateTime.Today);
        return Json(data);
    }

    public async Task<IActionResult> SeatMap(int seanceId)
    {
        var map = await _seatService.GetSeatMapAsync(seanceId);
        ViewBag.SeatMap = map;
        var vm = new VenteGuichetVm
        {
            SeanceId = seanceId,
            FilmTitre = map.FilmTitre,
            SalleNom = map.SalleNom,
            DateHeureDebut = map.DateDebut
        };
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
            ViewBag.SeatMap = await _seatService.GetSeatMapAsync(vm.SeanceId);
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
