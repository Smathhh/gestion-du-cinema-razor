using CineManager.dtos;

namespace CineManager.Services;

public interface ICashierService
{
    Task<List<SeanceDuJourDto>> GetSeancesDuJourAsync();
    Task<ResultatVente> VendreAsync(VenteGuichetDto vente, string caissierId);
    Task<decimal> CalculerMontantAsync(int seanceId, IEnumerable<int> siegeIds);
}
