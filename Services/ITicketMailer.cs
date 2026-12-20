using CineManager.Models.Entities;

namespace CineManager.Services;

public interface ITicketMailer
{
    Task EnvoyerConfirmationAsync(Reservation reservation, IEnumerable<Billet> billets);
    string ConstruireCorpsHtml(Reservation reservation, IEnumerable<Billet> billets);
}
