using CineManager.Data;
using CineManager.dtos;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Services.IMPL;

public class FilmCatalogService : IFilmCatalogService
{
    private readonly ApplicationDbContext _context;

    public FilmCatalogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<FilmCardDto>> SearchAsync(FilmFilterDto filtre, int page, int pageSize)
    {
        filtre ??= new FilmFilterDto();
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 10 : pageSize;

        IQueryable<Film> query = _context.Films.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtre.Keyword))
        {
            var keyword = filtre.Keyword.Trim();
            query = query.Where(f =>
                f.Titre.Contains(keyword) ||
                (!string.IsNullOrEmpty(f.Realisateur) && f.Realisateur.Contains(keyword)));
        }

        if (!string.IsNullOrWhiteSpace(filtre.Genre))
        {
            var genre = filtre.Genre.Trim();
            query = query.Where(f => f.Genre == genre);
        }

        if (!string.IsNullOrWhiteSpace(filtre.AgeRating))
        {
            var ageRating = filtre.AgeRating.Trim();
            query = query.Where(f => f.ClassificationAge == ageRating);
        }

        if (!string.IsNullOrWhiteSpace(filtre.Director))
        {
            var director = filtre.Director.Trim();
            query = query.Where(f => f.Realisateur == director);
        }

        if (filtre.OnlyNowShowing.HasValue)
        {
            query = query.Where(f => f.EstALAffiche == filtre.OnlyNowShowing.Value);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(f => f.EstALAffiche)
            .ThenBy(f => f.Titre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new FilmCardDto
            {
                Id = f.Id,
                Title = f.Titre,
                Genre = f.Genre,
                Director = f.Realisateur,
                AgeRating = f.ClassificationAge,
                DurationMinutes = f.DureeMinutes,
                PosterUrl = f.AfficheUrl,
                IsNowShowing = f.EstALAffiche
            })
            .ToListAsync();

        return new PagedResult<FilmCardDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<List<string>> GetGenresAsync()
    {
        return await _context.Films
            .AsNoTracking()
            .Where(f => !string.IsNullOrWhiteSpace(f.Genre))
            .Select(f => f.Genre!)
            .Distinct()
            .OrderBy(g => g)
            .ToListAsync();
    }

    public async Task<List<string>> GetRealisateursAsync()
    {
        return await _context.Films
            .AsNoTracking()
            .Where(f => !string.IsNullOrWhiteSpace(f.Realisateur))
            .Select(f => f.Realisateur!)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();
    }
}