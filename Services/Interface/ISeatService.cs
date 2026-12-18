using CineManager.dtos;

namespace CineManager.Services.Interface;

public interface ISeatService
{
    Task<SeatMapDto> GetSeatMapAsync(int seanceId);
    Task<bool> EstSiegeDisponibleAsync(int seanceId, int siegeId);
}