using CineManager.Models.DTOs;

namespace CineManager.Services.Interface;

public interface IExportService
{
    Task<byte[]> ExporterDashboardPdfAsync(DateTime debut, DateTime fin);
    Task<byte[]> ExporterDashboardExcelAsync(DateTime debut, DateTime fin);
    Task<byte[]> ExporterReservationsExcelAsync(DateTime debut, DateTime fin);
}
