using CineManager.Data;
using CineManager.dtos;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Services.IMPL
{
    public class FilmService : IFilmService
    {
        private readonly ApplicationDbContext _context;
        private readonly IFileUploadService _uploadService;

        public FilmService(ApplicationDbContext context, IFileUploadService uploadService)
        {
            _context = context;
            _uploadService = uploadService;
        }

        public async Task<PagedResult<Film>> GetAllAsync(string? recherche, int page, int pageSize)
        {
            var query = _context.Films.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(recherche))
            {
                string terme = recherche.Trim().ToLower();
                query = query.Where(f =>
                    (f.Titre != null && f.Titre.ToLower().Contains(terme)) ||
                    (f.Genre != null && f.Genre.ToLower().Contains(terme)) ||
                    (f.Realisateur != null && f.Realisateur.ToLower().Contains(terme)));
            }

            int totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(f => f.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Film>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<Film?> GetByIdAsync(int id)
        {
            return await _context.Films.FindAsync(id);
        }

        public async Task<int> CreateAsync(Film film, IFormFile? affiche)
        {
            if (affiche != null && affiche.Length > 0)
            {
                film.AfficheUrl = await _uploadService.SauvegarderAfficheAsync(affiche);
            }

            _context.Films.Add(film);
            await _context.SaveChangesAsync();
            return film.Id;
        }

        public async Task UpdateAsync(Film film, IFormFile? nouvelleAffiche)
        {
            var existant = await _context.Films.FindAsync(film.Id)
                ?? throw new KeyNotFoundException("Film introuvable.");

            existant.Titre = film.Titre;
            existant.Synopsis = film.Synopsis;
            existant.DureeMinutes = film.DureeMinutes;
            existant.Genre = film.Genre;
            existant.Realisateur = film.Realisateur;
            existant.ClassificationAge = film.ClassificationAge;
            existant.EstALAffiche = film.EstALAffiche;

            if (nouvelleAffiche != null && nouvelleAffiche.Length > 0)
            {
                string? ancienneUrl = existant.AfficheUrl;
                existant.AfficheUrl = await _uploadService.SauvegarderAfficheAsync(nouvelleAffiche);
                _uploadService.SupprimerAffiche(ancienneUrl);
            }

            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var film = await _context.Films
                .Include(f => f.Seances)
                .FirstOrDefaultAsync(f => f.Id == id)
                ?? throw new KeyNotFoundException("Film introuvable.");

            if (film.Seances != null && film.Seances.Any(s => !s.EstAnnulee && s.DateHeureDebut > DateTime.Now))
            {
                throw new InvalidOperationException("Impossible de supprimer ce film : des séances futures sont programmées.");
            }

            _uploadService.SupprimerAffiche(film.AfficheUrl);
            _context.Films.Remove(film);
            await _context.SaveChangesAsync();
        }
    }
}