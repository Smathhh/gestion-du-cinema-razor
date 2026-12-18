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

    public async Task<FilmDetailsDto?> GetDetailsAsync(int id, DateTime? date)
    {
        var film = await _context.Films
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == id);

        if (film is null)
            return null;

        var seancesQuery = _context.Seances
            .AsNoTracking()
            .Where(s => s.FilmId == id && !s.EstAnnulee);

        if (date.HasValue)
        {
            var jour = date.Value.Date;
            seancesQuery = seancesQuery.Where(s => s.DateHeureDebut.Date == jour);
        }

        var tarifs = await _context.Tarifs
            .AsNoTracking()
            .ToListAsync();

        var seancesBrutes = await seancesQuery
            .OrderBy(s => s.DateHeureDebut)
            .Select(s => new
            {
                s.Id,
                s.DateHeureDebut,
                s.DateHeureFin,
                SalleNom = s.Salle.Nom,
                TypeSalle = s.Salle.Type,
                s.Type
            })
            .ToListAsync();

        var seances = seancesBrutes.Select(s =>
        {
            var tarif = tarifs.FirstOrDefault(t => t.TypeSalle == s.TypeSalle && t.TypeSeance == s.Type);
            return new SeanceSlotDto
            {
                Id = s.Id,
                DateDebut = s.DateHeureDebut,
                DateFin = s.DateHeureFin,
                SalleNom = s.SalleNom,
                TypeSalle = s.TypeSalle.ToString(),
                TypeSeance = s.Type.ToString(),
                EstEvenement = s.Type == TypeSeance.Evenement,
                Prix = tarif?.Prix ?? 0m
            };
        }).ToList();

        return new FilmDetailsDto
        {
            Id = film.Id,
            Titre = film.Titre,
            Synopsis = film.Synopsis,
            DureeMinutes = film.DureeMinutes,
            Genre = film.Genre,
            Realisateur = film.Realisateur,
            Classification = film.ClassificationAge,
            AfficheUrl = film.AfficheUrl,
            EstALAffiche = film.EstALAffiche,
            Seances = seances
        };
    }
}