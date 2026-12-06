using CineManager.Data;
using CineManager.dtos;
using CineManager.Services.Interface;
using CineManager.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Controllers;

public class FilmsController : Controller
{
    private readonly IFilmCatalogService _filmCatalogService;
    private readonly ApplicationDbContext _context;

    public FilmsController(IFilmCatalogService filmCatalogService, ApplicationDbContext context)
    {
        _filmCatalogService = filmCatalogService;
        _context = context;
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
}