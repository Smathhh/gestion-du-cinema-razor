using CineManager.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace CineManager.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Administrateur")]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    public async Task<IActionResult> Index(DateTime? debut, DateTime? fin)
    {
        var dateFin = (fin ?? DateTime.Today).Date.AddDays(1).AddTicks(-1);
        var dateDebut = (debut ?? DateTime.Today.AddDays(-30)).Date;

        ViewBag.Debut = dateDebut.ToString("yyyy-MM-dd");
        ViewBag.Fin = dateFin.ToString("yyyy-MM-dd");

        var resume = await _dashboardService.GetResumeAsync(dateDebut, dateFin);
        ViewBag.Occupation = await _dashboardService.GetTauxOccupationParSalleAsync(dateDebut, dateFin);
        ViewBag.TopFilms = await _dashboardService.GetFilmsLesPlusVusAsync(5, dateDebut, dateFin);

        return View(resume);
    }

    [HttpGet]
    public async Task<IActionResult> DataJson(DateTime? debut, DateTime? fin)
    {
        var dateFin = (fin ?? DateTime.Today).Date.AddDays(1).AddTicks(-1);
        var dateDebut = (debut ?? DateTime.Today.AddDays(-30)).Date;

        var frequentation = await _dashboardService.GetFrequentationAsync(dateDebut, dateFin);
        var recettes = await _dashboardService.GetRecettesAsync(dateDebut, dateFin);
        var occupation = await _dashboardService.GetTauxOccupationParSalleAsync(dateDebut, dateFin);

        return Json(new { frequentation, recettes, occupation });
    }
}
