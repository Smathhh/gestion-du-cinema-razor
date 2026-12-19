using CineManager.Models.Entities;
using CineManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace CineManager.Areas.Admin.Controllers;
[Area("Admin"), Authorize(Roles = "Administrateur")]
public class SallesController : Controller
{
    private readonly ISalleService _service;
    private readonly IAuditService _audit;
    public SallesController(ISalleService service, IAuditService audit)
    { _service = service; _audit = audit; }
    public async Task<IActionResult> Index() => View(await _service.ListAsync());
    public IActionResult Create() => View(new Salle());
    [HttpPost]
    public async Task<IActionResult> Create(Salle salle)
    {
        ModelState.Remove(nameof(Salle.Sieges));
        ModelState.Remove(nameof(Salle.Seances));
        if (!ModelState.IsValid) return View(salle);
        await _service.CreerAsync(salle);
        await _audit.LogAsync("CreationSalle", $"{salle.Nom} ({salle.Type}) - {salle.Capacite} places");
        TempData["Succes"] = "Salle créée avec ses sièges.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, erreur) = await _service.SupprimerAsync(id);
        if (ok) await _audit.LogAsync("SuppressionSalle", $"Salle #{id}");
        else TempData["Erreur"] = erreur;
        return RedirectToAction(nameof(Index));
    }
}