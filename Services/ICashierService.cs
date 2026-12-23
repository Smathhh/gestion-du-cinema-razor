using CineManager.dtos;
using CineManager.DTOs;

namespace CineManager.Services;

public interface ICashierService
{
    Task<List<SeanceDuJourDto>> GetSeancesDuJourAsync();
    Task<ResultatVente> VendreAsync(VenteGuichetDto vente, string caissierId);
    Task<decimal> CalculerMontantAsync(int seanceId, IEnumerable<int> siegeIds);
    Task<List<RemplissageDto>> GetRemplissageAsync(DateTime jour);

}
