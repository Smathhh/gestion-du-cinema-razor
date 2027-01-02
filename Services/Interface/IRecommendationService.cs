using CineManager.dtos;

namespace CineManager.Services.Interface;

public record RecommendedFilmDto(FilmCardDto Film, string Raison);

public interface IRecommendationService
{
    Task<List<RecommendedFilmDto>> GetRecommendationsAsync(string? userId, int count = 4);
    Task<List<FilmCardDto>> GetSimilarFilmsAsync(int filmId, int count = 3);
}
