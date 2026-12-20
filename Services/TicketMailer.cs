using System.Net;
using System.Text;
using CineManager.Models.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace CineManager.Services;

public class TicketMailer : ITicketMailer
{
    private readonly IEmailService _emailService;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<TicketMailer> _logger;

    public TicketMailer(
        IEmailService emailService,
        IWebHostEnvironment env,
        ILogger<TicketMailer> logger)
    {
        _emailService = emailService;
        _env = env;
        _logger = logger;
    }

    public async Task EnvoyerConfirmationAsync(Reservation reservation, IEnumerable<Billet> billets)
    {
        try
        {
            var listeBillets = billets.ToList();
            var destinataire = reservation.User?.Email;

            if (string.IsNullOrWhiteSpace(destinataire))
            {
                _logger.LogWarning(
                    "Envoi confirmation annulé : aucun e-mail pour la réservation {ReservationId}.",
                    reservation.Id);
                return;
            }

            var htmlBody = ConstruireCorpsHtml(reservation, listeBillets);
            var sujet = $"Confirmation de réservation #{reservation.Id} — CineManager";

            await _emailService.SendAsync(destinataire, sujet, htmlBody);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Échec de l'envoi de l'e-mail de confirmation pour la réservation {ReservationId}.",
                reservation.Id);
        }
    }

    public string ConstruireCorpsHtml(Reservation reservation, IEnumerable<Billet> billets)
    {
        var listeBillets = billets.ToList();

        var templatePath = Path.Combine(_env.ContentRootPath, "Templates", "ConfirmationEmail.html");
        var template = File.Exists(templatePath)
            ? File.ReadAllText(templatePath)
            : "<p>Réservation #{{ReservationId}} — {{Film}} ({{Salle}}, {{Heure}})</p><table>{{BilletsRows}}</table>";

        var filmTitre = reservation.Seance?.Film?.Titre ?? "Film";
        var salleNom = reservation.Seance?.Salle?.Nom ?? "Salle";
        var dateHeure = reservation.Seance != null
            ? reservation.Seance.DateHeureDebut.ToString("dd/MM/yyyy HH:mm")
            : "-";

        var sieges = reservation.Sieges?
            .Select(rs => rs.Siege != null
                ? $"Siège #{rs.Siege.Id}"
                : $"Siège #{rs.SiegeId}")
            .Distinct()
            .ToList() ?? [];

        var siegesResume = sieges.Count > 0 ? string.Join(", ", sieges) : "-";

        var rowsBuilder = new StringBuilder();
        foreach (var billet in listeBillets)
        {
            var reference = WebUtility.HtmlEncode(billet.Reference ?? $"BILLET-{billet.Id}");
            var siegeLabel = WebUtility.HtmlEncode(siegesResume);
            var qrHtml = $"<code>{reference}</code>";

            rowsBuilder.AppendLine($"<tr><td>{reference}</td><td>{siegeLabel}</td><td>{qrHtml}</td></tr>");
        }

        return template
            .Replace("{{ReservationId}}", reservation.Id.ToString())
            .Replace("{{Film}}", WebUtility.HtmlEncode(filmTitre))
            .Replace("{{Salle}}", WebUtility.HtmlEncode(salleNom))
            .Replace("{{Heure}}", WebUtility.HtmlEncode(dateHeure))
            .Replace("{{Sieges}}", WebUtility.HtmlEncode(siegesResume))
            .Replace("{{BilletsRows}}", rowsBuilder.ToString());
    }
}
