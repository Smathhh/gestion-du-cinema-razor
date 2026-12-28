using System.Net.Http.Json;
using CineManager.Services.Interface;

namespace CineManager.Services;

public class SynopsisGeneratorService : ISynopsisGeneratorService
{
    private readonly HttpClient _http;
    private readonly ILogger<SynopsisGeneratorService> _logger;

    public SynopsisGeneratorService(HttpClient http, ILogger<SynopsisGeneratorService> logger)
    {
        _http = http;
        _logger = logger;
        _http.Timeout = TimeSpan.FromSeconds(5);
    }

    public async Task<string> GenererAsync(string titre, string genre, CancellationToken ct)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(5));

            // Adapter l'endpoint/payload selon la config AiOptions d'Aymane
            var response = await _http.PostAsJsonAsync("synopsis", new { titre, genre }, cts.Token);
            if (!response.IsSuccessStatusCode)
                return SynopsisDeSecours(titre, genre);

            var texte = await response.Content.ReadAsStringAsync(cts.Token);
            return string.IsNullOrWhiteSpace(texte) ? SynopsisDeSecours(titre, genre) : texte.Trim();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            _logger.LogWarning(ex, "Fallback synopsis activé pour {Titre}", titre);
            return SynopsisDeSecours(titre, genre);
        }
    }

    public async Task<string> ReformulerAsync(string synopsisExistant, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(synopsisExistant))
            return string.Empty;

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(5));

            var response = await _http.PostAsJsonAsync("reformuler", new { texte = synopsisExistant }, cts.Token);
            if (!response.IsSuccessStatusCode)
                return synopsisExistant.Trim();

            var texte = await response.Content.ReadAsStringAsync(cts.Token);
            return string.IsNullOrWhiteSpace(texte) ? synopsisExistant.Trim() : texte.Trim();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            _logger.LogWarning(ex, "Fallback reformulation activé");
            return synopsisExistant.Trim();
        }
    }

    public string SynopsisDeSecours(string titre, string genre)
        => $"Dans « {titre} » ({genre}), une rencontre inattendue bouscule l'équilibre des personnages et les pousse à faire un choix décisif.";
}
