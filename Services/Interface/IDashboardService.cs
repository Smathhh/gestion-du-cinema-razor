using CineManager.Models.DTOs;
namespace CineManager.Services.Interface;

public interface IDashboardService
{
    Task<DashboardDto> GetResumeAsync(DateTime debut, DateTime fin);
    Task<List<OccupationSalleDto>> GetTauxOccupationParSalleAsync(DateTime debut, DateTime fin);
    Task<List<PointSerieDto>> GetFrequentationAsync(DateTime debut, DateTime fin);
    Task<List<PointSerieDto>> GetRecettesAsync(DateTime debut, DateTime fin);
    Task<List<FilmTopDto>> GetFilmsLesPlusVusAsync(int nombre, DateTime debut, DateTime fin);
}
