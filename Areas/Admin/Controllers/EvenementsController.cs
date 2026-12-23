using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Administrateur")]
public class EvenementsController : Controller
{
    private readonly IEvenementService _evenementService;
    private readonly ApplicationDbContext _db;

    public EvenementsController(IEvenementService evenementService, ApplicationDbContext db)
    {
        _evenementService = evenementService;
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var events = await _evenementService.GetEvenementsAsync();
        return View(events);
    }

    public async Task<IActionResult> Create()
    {
        await ChargerListesAsync();
        return View(new Seance
        {
            DateHeureDebut = DateTime.Now.AddDays(1),
            Type = TypeSeance.Evenement
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Seance seance)
    {
        var resultat = await _evenementService.CreerEvenementAsync(seance);
        if (!resultat.Succes)
        {
            ModelState.AddModelError(string.Empty, resultat.Erreur ?? "Erreur lors de la création.");
            await ChargerListesAsync();
            return View(seance);
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var seance = await _db.Seances.FindAsync(id);
        if (seance is null) return NotFound();

        await ChargerListesAsync();
        return View(seance);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Seance seance)
    {
        if (id != seance.Id) return BadRequest();

        try
        {
            await _evenementService.ModifierEvenementAsync(seance);
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await ChargerListesAsync();
            return View(seance);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id)
    {
        await _evenementService.AnnulerEvenementAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private async Task ChargerListesAsync()
    {
        ViewBag.Films = new SelectList(await _db.Films.OrderBy(f => f.Titre).ToListAsync(), "Id", "Titre");
        ViewBag.Salles = new SelectList(await _db.Salles.OrderBy(s => s.Nom).ToListAsync(), "Id", "Nom");
    }
}
