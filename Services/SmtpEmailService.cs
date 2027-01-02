using System.Net;
using System.Net.Mail;

namespace CineManager.Services;

public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _cfg;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IConfiguration cfg, ILogger<SmtpEmailService> logger)
    {
        _cfg = cfg;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string htmlBody)
    {
        var host = _cfg["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogInformation("SMTP non configuré — Email simulé -> {To} | {Subject}", to, subject);
            return;
        }

        var port = int.TryParse(_cfg["Smtp:Port"], out var p) ? p : 587;
        var user = _cfg["Smtp:User"];
        var password = _cfg["Smtp:Password"];
        var from = _cfg["Smtp:From"];
        if (string.IsNullOrWhiteSpace(from))
            from = !string.IsNullOrWhiteSpace(user) ? user : "no-reply@cinemanager.ma";
        var fromName = _cfg["Smtp:FromName"];
        if (string.IsNullOrWhiteSpace(fromName))
            fromName = "CineManager";
        var enableSsl = !bool.TryParse(_cfg["Smtp:EnableSsl"], out var ssl) || ssl;

        try
        {
            using var msg = new MailMessage
            {
                From = new MailAddress(from, fromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            msg.To.Add(to);

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = enableSsl,
                Timeout = 10000
            };

            if (!string.IsNullOrWhiteSpace(user))
                client.Credentials = new NetworkCredential(user, password ?? string.Empty);

            await client.SendMailAsync(msg);
            _logger.LogInformation("Email envoyé avec succès -> {To} | {Subject}", to, subject);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Échec d'envoi email -> {To} | {Subject}", to, subject);
        }
    }
}
