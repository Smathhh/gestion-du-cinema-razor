using CineManager.dtos;

namespace CineManager.Services.Interface;

public interface IBookingService
{
    Task<(bool Ok, string? Error, DateTime? ExpireLe)> VerrouillerSiegesAsync(
        int seanceId,
        IReadOnlyCollection<int> siegeIds,
        string userId,
        int dureeMinutes = 10);

    Task LibererVerrousUtilisateurAsync(int seanceId, string userId);

    Task<(bool Ok, string? Error, BookingConfirmationDto? Confirmation)> ConfirmerReservationAsync(
        int seanceId,
        IReadOnlyCollection<int> siegeIds,
        string? userId,
        string? codePromo = null,
        bool venteGuichet = false,
        string? caissierId = null,
        string? codeBonCadeau = null);

    Task<BookingConfirmationDto?> GetConfirmationAsync(int reservationId, string? userId, bool isStaff = false);
}
