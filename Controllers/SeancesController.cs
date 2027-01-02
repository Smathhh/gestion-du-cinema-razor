using CineManager.Data;
using CineManager.Models.ViewModels;
using CineManager.Services;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Administrateur")]
public class SeancesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ISeanceService _service;
    private readonly IAuditService _audit;
    private readonly IAffluencePredictionService _affluenceService;

    public SeancesController(
        ApplicationDbContext db,
        ISeanceService service,
        IAuditService audit,
        IAffluencePredictionService affluenceService)
    {
        _db = db;
        _service = service;
        _audit = audit;
        _affluenceService = affluenceService;
    }

    public async Task<IActionResult> Index()
    {
        var seances = await _db.Seances
            .Include(s => s.Film)
            .Include(s => s.Salle)
            .Where(s => s.DateHeureFin >= DateTime.Now)
            .OrderBy(s => s.DateHeureDebut)
            .AsNoTracking()
            .ToListAsync();

        return View(seances);
    }

    [HttpGet]
    public async Task<IActionResult> EstimerAffluence(int filmId, int salleId, DateTime debut)
    {
        var pred = await _affluenceService.PredireAsync(filmId, salleId, debut);
        return Ok(pred);
    }

    public async Task<IActionResult> Create()
    {
        await ChargerListesAsync();
        return View(new SeanceFormVm());
    }

    [HttpPost]
    public async Task<IActionResult> Create(SeanceFormVm vm)
    {
        if (ModelState.IsValid)
        {
            var (ok, erreur) = await _service.CreerAsync(vm);
            if (ok)
            {
                await _audit.LogAsync("CreationSeance",
                    $"Film {vm.FilmId} salle {vm.SalleId} le {vm.DateHeureDebut:g}");
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", erreur!);
        }

        await ChargerListesAsync();
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Annuler(int id)
    {
        var (ok, erreur) = await _service.AnnulerAsync(id);
        if (ok) await _audit.LogAsync("AnnulationSeance", $"Séance #{id}");
        else TempData["Erreur"] = erreur;
        return RedirectToAction(nameof(Index));
    }

    private async Task ChargerListesAsync()
    {
        ViewBag.Films = new SelectList(await _db.Films.OrderBy(f => f.Titre).ToListAsync(), "Id", "Titre");
        ViewBag.Salles = new SelectList(await _db.Salles.OrderBy(s => s.Nom).ToListAsync(), "Id", "Nom");
    }
}
