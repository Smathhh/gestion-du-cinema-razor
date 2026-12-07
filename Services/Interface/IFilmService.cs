using CineManager.dtos;
using CineManager.Models.Entities;
using Microsoft.AspNetCore.Http;

namespace CineManager.Services.Interface
{
    public interface IFilmService
    {
        Task<PagedResult<Film>> GetAllAsync(string? recherche, int page, int pageSize);
        Task<Film?> GetByIdAsync(int id);
        Task<int> CreateAsync(Film film, IFormFile? affiche);
        Task UpdateAsync(Film film, IFormFile? nouvelleAffiche);
        Task DeleteAsync(int id);
    }
}