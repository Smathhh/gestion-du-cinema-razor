using System.Diagnostics;
using System.Security.Claims;
using CineManager.Data;
using CineManager.Models;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IRecommendationService _recommendations;

    public HomeController(ApplicationDbContext db, IRecommendationService recommendations)
    {
        _db = db;
        _recommendations = recommendations;
    }

    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        ViewBag.NbFilms = await _db.Films.AsNoTracking().CountAsync(f => f.EstALAffiche);
        ViewBag.NbSeances = await _db.Seances.AsNoTracking().CountAsync(s => !s.EstAnnulee && s.DateHeureDebut >= now);
        ViewBag.NbSalles = await _db.Salles.AsNoTracking().CountAsync();

        ViewBag.Recommandations = await _recommendations.GetRecommendationsAsync(userId, 4);

        ViewBag.FilmsALAffiche = await _db.Films
            .AsNoTracking()
            .Where(f => f.EstALAffiche)
            .OrderByDescending(f => f.Id)
            .Take(8)
            .ToListAsync();

        ViewBag.Evenements = await _db.Seances
            .AsNoTracking()
            .Include(s => s.Film)
            .Include(s => s.Salle)
            .Where(s => !s.EstAnnulee && s.Type == TypeSeance.Evenement && s.DateHeureDebut >= now)
            .OrderBy(s => s.DateHeureDebut)
            .Take(3)
            .ToListAsync();

        return View();
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
