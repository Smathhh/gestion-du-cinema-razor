using CineManager.dtos;

namespace CineManager.Services.Interface;

public interface IFilmCatalogService
{
    Task<PagedResult<FilmCardDto>> SearchAsync(FilmFilterDto filtre, int page, int pageSize);
    Task<List<string>> GetGenresAsync();
    Task<List<string>> GetRealisateursAsync();
    Task<FilmDetailsDto?> GetDetailsAsync(int id, DateTime? date);
}