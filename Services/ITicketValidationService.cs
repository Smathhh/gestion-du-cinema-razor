using CineManager.dtos;

namespace CineManager.Services;

public interface ITicketValidationService
{
    Task<ResultatValidation> ValiderParReferenceAsync(string reference, string caissierId);
    Task<List<TicketDto>> RechercherParNomAsync(string nom);
    Task<ResultatValidation> ValiderParIdAsync(int billetId, string caissierId);
}
