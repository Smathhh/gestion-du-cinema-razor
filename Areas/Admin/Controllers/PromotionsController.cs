using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Administrateur")]
public class PromotionsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;

    public PromotionsController(ApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.CodesPromo = await _db.CodesPromo.AsNoTracking().OrderByDescending(c => c.Id).ToListAsync();
        ViewBag.HappyHours = await _db.HappyHours.AsNoTracking().OrderBy(h => h.HeureDebut).ToListAsync();
        ViewBag.BonsCadeaux = await _db.BonsCadeaux.AsNoTracking().OrderByDescending(b => b.Id).Take(30).ToListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreerPromo(string code, decimal pourcentageRemise, int utilisationsMax, DateTime dateExpiration)
    {
        if (string.IsNullOrWhiteSpace(code) || pourcentageRemise <= 0 || pourcentageRemise > 100)
        {
            TempData["Erreur"] = "Code promo ou pourcentage invalide (1 à 100%).";
            return RedirectToAction(nameof(Index));
        }

        var codeNorm = code.Trim().ToUpperInvariant();
        if (await _db.CodesPromo.AnyAsync(c => c.Code.ToUpper() == codeNorm))
        {
            TempData["Erreur"] = $"Le code {codeNorm} existe déjà.";
            return RedirectToAction(nameof(Index));
        }

        _db.CodesPromo.Add(new CodePromo
        {
            Code = codeNorm,
            PourcentageRemise = pourcentageRemise,
            UtilisationsMax = Math.Max(1, utilisationsMax),
            DateExpiration = dateExpiration,
            EstActif = true
        });
        await _db.SaveChangesAsync();
        await _audit.LogAsync("CreationCodePromo", $"{codeNorm} (-{pourcentageRemise:0}%)");
        TempData["Succes"] = $"Code promo {codeNorm} créé.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePromo(int id)
    {
        var promo = await _db.CodesPromo.FindAsync(id);
        if (promo is not null)
        {
            promo.EstActif = !promo.EstActif;
            await _db.SaveChangesAsync();
            await _audit.LogAsync("ToggleCodePromo", $"{promo.Code} -> {(promo.EstActif ? "Actif" : "Inactif")}");
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreerHappyHour(TimeSpan heureDebut, TimeSpan heureFin, decimal pourcentageRemise)
    {
        if (heureFin <= heureDebut || pourcentageRemise <= 0 || pourcentageRemise > 90)
        {
            TempData["Erreur"] = "Créneau Happy Hour ou remise invalide.";
            return RedirectToAction(nameof(Index));
        }

        _db.HappyHours.Add(new HappyHour
        {
            HeureDebut = heureDebut,
            HeureFin = heureFin,
            PourcentageRemise = pourcentageRemise,
            EstActif = true
        });
        await _db.SaveChangesAsync();
        await _audit.LogAsync("CreationHappyHour", $"{heureDebut:hh\\:mm}-{heureFin:hh\\:mm} (-{pourcentageRemise:0}%)");
        TempData["Succes"] = "Créneau Happy Hour ajouté.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleHappyHour(int id)
    {
        var hh = await _db.HappyHours.FindAsync(id);
        if (hh is not null)
        {
            hh.EstActif = !hh.EstActif;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
