using CineManager.Data;
using CineManager.dtos;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Services;

public class RecommendationService : IRecommendationService
{
    private readonly ApplicationDbContext _db;

    public RecommendationService(ApplicationDbContext db) => _db = db;

    public async Task<List<RecommendedFilmDto>> GetRecommendationsAsync(string? userId, int count = 4)
    {
        var films = await _db.Films
            .AsNoTracking()
            .Where(f => f.EstALAffiche)
            .ToListAsync();

        if (films.Count == 0)
            return new List<RecommendedFilmDto>();

        var favoriteGenres = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var favoriteDirectors = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var alreadySeenIds = new HashSet<int>();

        if (!string.IsNullOrWhiteSpace(userId))
        {
            var favFilms = await _db.Favoris
                .AsNoTracking()
                .Include(f => f.Film)
                .Where(f => f.UserId == userId)
                .Select(f => f.Film)
                .ToListAsync();

            foreach (var f in favFilms)
            {
                if (!string.IsNullOrWhiteSpace(f.Genre))
                    favoriteGenres[f.Genre] = favoriteGenres.GetValueOrDefault(f.Genre) + 3;
                if (!string.IsNullOrWhiteSpace(f.Realisateur))
                    favoriteDirectors[f.Realisateur] = favoriteDirectors.GetValueOrDefault(f.Realisateur) + 2;
            }

            var bookedFilms = await _db.Reservations
                .AsNoTracking()
                .Include(r => r.Seance).ThenInclude(s => s.Film)
                .Where(r => r.UserId == userId && r.Statut == StatutReservation.Payee)
                .Select(r => r.Seance.Film)
                .ToListAsync();

            foreach (var f in bookedFilms)
            {
                alreadySeenIds.Add(f.Id);
                if (!string.IsNullOrWhiteSpace(f.Genre))
                    favoriteGenres[f.Genre] = favoriteGenres.GetValueOrDefault(f.Genre) + 2;
                if (!string.IsNullOrWhiteSpace(f.Realisateur))
                    favoriteDirectors[f.Realisateur] = favoriteDirectors.GetValueOrDefault(f.Realisateur) + 1;
            }
        }

        // Popularité globale comme signal complémentaire
        var popularite = await _db.Reservations
            .AsNoTracking()
            .Where(r => r.Statut == StatutReservation.Payee)
            .GroupBy(r => r.Seance.FilmId)
            .Select(g => new { FilmId = g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.FilmId, x => x.Total);

        var scored = films.Select(f =>
        {
            var score = 0;
            string raison = "Tendance à l'affiche";

            if (!string.IsNullOrWhiteSpace(f.Genre) && favoriteGenres.TryGetValue(f.Genre, out var gScore))
            {
                score += gScore * 10;
                raison = $"Parce que vous aimez le genre {f.Genre}";
            }
            if (!string.IsNullOrWhiteSpace(f.Realisateur) && favoriteDirectors.TryGetValue(f.Realisateur, out var dScore))
            {
                score += dScore * 8;
                raison = $"Réalisé par {f.Realisateur}";
            }
            if (alreadySeenIds.Contains(f.Id))
            {
                score -= 15;
            }
            score += popularite.GetValueOrDefault(f.Id, 0);

            return new { Film = f, Score = score, Raison = raison };
        })
        .OrderByDescending(x => x.Score)
        .ThenBy(x => x.Film.Titre)
        .Take(count)
        .Select(x => new RecommendedFilmDto(ToCardDto(x.Film), x.Raison))
        .ToList();

        return scored;
    }

    public async Task<List<FilmCardDto>> GetSimilarFilmsAsync(int filmId, int count = 3)
    {
        var source = await _db.Films.AsNoTracking().FirstOrDefaultAsync(f => f.Id == filmId);
        if (source is null)
            return new List<FilmCardDto>();

        var others = await _db.Films
            .AsNoTracking()
            .Where(f => f.Id != filmId && f.EstALAffiche)
            .ToListAsync();

        return others
            .Select(f => new
            {
                Film = f,
                Score = (string.Equals(f.Genre, source.Genre, StringComparison.OrdinalIgnoreCase) ? 3 : 0)
                      + (!string.IsNullOrWhiteSpace(source.Realisateur) && string.Equals(f.Realisateur, source.Realisateur, StringComparison.OrdinalIgnoreCase) ? 2 : 0)
                      + (string.Equals(f.ClassificationAge, source.ClassificationAge, StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            })
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Film.Titre)
            .Take(count)
            .Select(x => ToCardDto(x.Film))
            .ToList();
    }

    private static FilmCardDto ToCardDto(Film f) => new()
    {
        Id = f.Id,
        Title = f.Titre,
        Genre = f.Genre,
        Director = f.Realisateur,
        AgeRating = f.ClassificationAge,
        DurationMinutes = f.DureeMinutes,
        PosterUrl = f.AfficheUrl,
        IsNowShowing = f.EstALAffiche
    };
}
