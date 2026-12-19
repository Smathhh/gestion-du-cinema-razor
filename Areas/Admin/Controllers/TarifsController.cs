using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Administrateur")]
public class TarifsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;

    public TarifsController(ApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    // GET: /Admin/Tarifs
    public async Task<IActionResult> Index()
    {
        var tarifs = await _db.Tarifs
            .AsNoTracking()
            .OrderBy(t => t.TypeSalle)
            .ThenBy(t => t.TypeSeance)
            .ToListAsync();
        return View(tarifs);
    }

    // GET: /Admin/Tarifs/Create
    public IActionResult Create() => View(new Tarif());

    // POST: /Admin/Tarifs/Create
    [HttpPost]
    public async Task<IActionResult> Create(Tarif tarif)
    {
        if (!ModelState.IsValid) return View(tarif);

        bool existe = await _db.Tarifs.AnyAsync(t =>
            t.TypeSalle == tarif.TypeSalle && t.TypeSeance == tarif.TypeSeance);

        if (existe)
        {
            ModelState.AddModelError("", "Un tarif existe déjà pour cette combinaison.");
            return View(tarif);
        }

        _db.Tarifs.Add(tarif);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("CreationTarif",
            $"{tarif.TypeSalle}/{tarif.TypeSeance} = {tarif.Prix} MAD");

        TempData["Succes"] = "Tarif créé.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Tarifs/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var tarif = await _db.Tarifs.FindAsync(id);
        if (tarif is null) return NotFound();
        return View(tarif);
    }

    // POST: /Admin/Tarifs/Edit/5
    [HttpPost]
    public async Task<IActionResult> Edit(int id, Tarif tarif)
    {
        if (id != tarif.Id) return BadRequest();
        if (!ModelState.IsValid) return View(tarif);

        bool doublon = await _db.Tarifs.AnyAsync(t =>
            t.Id != id &&
            t.TypeSalle == tarif.TypeSalle &&
            t.TypeSeance == tarif.TypeSeance);

        if (doublon)
        {
            ModelState.AddModelError("", "Un tarif existe déjà pour cette combinaison.");
            return View(tarif);
        }

        _db.Tarifs.Update(tarif);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("ModificationTarif",
            $"{tarif.TypeSalle}/{tarif.TypeSeance} = {tarif.Prix} MAD");

        TempData["Succes"] = "Tarif modifié.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Tarifs/Delete/5
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var tarif = await _db.Tarifs.FindAsync(id);
        if (tarif is null) return NotFound();

        _db.Tarifs.Remove(tarif);
        await _db.SaveChangesAsync();
        await _audit.LogAsync("SuppressionTarif", $"Tarif #{id}");

        TempData["Succes"] = "Tarif supprimé.";
        return RedirectToAction(nameof(Index));
    }
}