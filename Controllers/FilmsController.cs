using CineManager.Data;
using CineManager.dtos;
using CineManager.Models.Entities;
using CineManager.Models.ViewModels;
using CineManager.Services;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Controllers;

public class FilmsController : Controller
{
    private readonly IFilmCatalogService _filmCatalogService;
    private readonly ApplicationDbContext _context;
    private readonly IAfficheService _affiches;
    private readonly IRecommendationService _recommendations;

    public FilmsController(
        IFilmCatalogService filmCatalogService,
        ApplicationDbContext context,
        IAfficheService affiches,
        IRecommendationService recommendations)
    {
        _filmCatalogService = filmCatalogService;
        _context = context;
        _affiches = affiches;
        _recommendations = recommendations;
    }

    [HttpGet]
    public async Task<IActionResult> Index(FilmFilterDto f, int page = 1)
    {
        f ??= new FilmFilterDto();
        page = page < 1 ? 1 : page;
        const int pageSize = 8;

        f.Page = page;
        f.PageSize = pageSize;

        var pagedResult = await _filmCatalogService.SearchAsync(f, page, pageSize);
        var genres = await _filmCatalogService.GetGenresAsync();
        var realisateurs = await _filmCatalogService.GetRealisateursAsync();

        var classificationsAge = await _context.Films
            .AsNoTracking()
            .Where(film => !string.IsNullOrWhiteSpace(film.ClassificationAge))
            .Select(film => film.ClassificationAge!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        var filterVm = new FilmFilterVm
        {
            Keyword = f.Keyword,
            Genre = f.Genre,
            AgeRating = f.AgeRating,
            Director = f.Director,
            OnlyNowShowing = f.OnlyNowShowing,
            Page = page,
            PageSize = pageSize
        };

        var viewModel = CatalogueVm.FromPagedResult(
            pagedResult,
            filterVm,
            genres,
            classificationsAge,
            realisateurs);

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, DateTime? date)
    {
        var details = await _filmCatalogService.GetDetailsAsync(id, date);
        if (details is null)
            return NotFound();

        var seancesParJour = details.Seances
            .GroupBy(s => DateOnly.FromDateTime(s.DateDebut))
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.OrderBy(s => s.DateDebut).ToList());

        var vm = new FilmDetailsVm
        {
            Film = details,
            DateSelectionnee = date?.Date,
            SeancesParJour = seancesParJour
        };

        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        ViewBag.EstFavori = !string.IsNullOrEmpty(userId)
            && await _context.Favoris.AsNoTracking().AnyAsync(f => f.UserId == userId && f.FilmId == id);
        ViewBag.FilmsSimilaires = await _recommendations.GetSimilarFilmsAsync(id, 3);

        return View(vm);
    }

    [Authorize(Roles = "Administrateur")]
    [HttpPost]
    public async Task<IActionResult> Create(Film film, IFormFile? affiche)
    {
        ModelState.Remove(nameof(Film.Seances));
        if (!ModelState.IsValid) return View(film);

        if (affiche is { Length: > 0 })
        {
            var (ok, url, erreur) = await _affiches.EnregistrerAsync(affiche);
            if (!ok)
            {
                ModelState.AddModelError("affiche", erreur!);
                return View(film);
            }
            film.AfficheUrl = url;
        }

        _context.Films.Add(film);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}