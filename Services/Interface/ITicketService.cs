using CineManager.Models.DTOs;
using CineManager.Models.Entities;

namespace CineManager.Services.Interface;

public interface ITicketService
{
    Task<List<Billet>> GenererBilletsAsync(Reservation reservation); // appelee apres paiement
    string GenererReference();                                       // ex. CIN-2026-XXXXXX
    Task<TicketDto?> GetByReferenceAsync(string reference);
    Task<List<TicketDto>> GetParReservationAsync(int reservationId, string userId);
    Task<byte[]> TelechargerPdfAsync(int billetId, string userId);   // QuestPDF
}
