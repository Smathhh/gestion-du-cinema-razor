using System.Net.Http.Json;
using System.Text.Json;
using CineManager.Services.Interface;

namespace CineManager.Services;

public class SynopsisGeneratorService : ISynopsisGeneratorService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<SynopsisGeneratorService> _logger;

    public SynopsisGeneratorService(HttpClient http, IConfiguration config, ILogger<SynopsisGeneratorService> logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
        _http.Timeout = TimeSpan.FromSeconds(5);
    }

    public async Task<string> GenererAsync(string titre, string genre, CancellationToken ct)
    {
        var apiKey = _config["Ai:ApiKey"] ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var prompt = $"Rédige un synopsis de cinéma captivant en français (3 à 4 phrases, sans spoilers) pour un film intitulé « {titre} » de genre « {genre} ».";
            var gemini = await TryGeminiAsync(apiKey, prompt, ct);
            if (!string.IsNullOrWhiteSpace(gemini)) return gemini;
        }

        try
        {
            if (_http.BaseAddress is not null)
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(5));
                var response = await _http.PostAsJsonAsync("synopsis", new { titre, genre }, cts.Token);
                if (response.IsSuccessStatusCode)
                {
                    var texte = await response.Content.ReadAsStringAsync(cts.Token);
                    if (!string.IsNullOrWhiteSpace(texte)) return texte.Trim();
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            _logger.LogWarning(ex, "Fallback synopsis activé pour {Titre}", titre);
        }

        return SynopsisDeSecours(titre, genre);
    }

    public async Task<string> ReformulerAsync(string synopsisExistant, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(synopsisExistant))
            return string.Empty;

        var apiKey = _config["Ai:ApiKey"] ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var prompt = $"Reformule ce synopsis de film en français dans un style cinématographique fluide et professionnel :\n{synopsisExistant}";
            var gemini = await TryGeminiAsync(apiKey, prompt, ct);
            if (!string.IsNullOrWhiteSpace(gemini)) return gemini;
        }

        return synopsisExistant.Trim();
    }

    private async Task<string?> TryGeminiAsync(string apiKey, string prompt, CancellationToken ct)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(5));
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent?key={apiKey}";
            var payload = new { contents = new[] { new { parts = new[] { new { text = prompt } } } } };
            var res = await _http.PostAsJsonAsync(url, payload, cts.Token);
            if (!res.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(cts.Token));
            return doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString()?.Trim();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or KeyNotFoundException)
        {
            _logger.LogWarning(ex, "API Gemini indisponible pour la génération de synopsis.");
            return null;
        }
    }

    public string SynopsisDeSecours(string titre, string genre)
    {
        var g = (genre ?? "Drame").ToLowerInvariant();
        if (g.Contains("action"))
            return $"Dans « {titre} », une opération à haut risque tourne au piège et propulse ses héros dans une course effrénée contre la montre. Entre trahisons et alliances inattendues, chaque seconde compte pour éviter le pire.";
        if (g.Contains("science"))
            return $"« {titre} » entraîne les spectateurs au-delà des frontières connues de la science et du temps. Face à un phénomène sans précédent, une équipe de pionniers doit remettre en question tout ce qu'elle croyait possible.";
        if (g.Contains("animation"))
            return $"Dans « {titre} », un jeune héros plein d'audace s'embarque pour un voyage inoubliable à la découverte de soi. Porté par l'amitié et le courage, il devra affronter de grandes épreuves pour protéger les siens.";
        return $"Dans « {titre} » ({genre}), une rencontre inattendue bouscule l'équilibre des personnages et les pousse à faire un choix décisif. Un récit intense qui explore les émotions humaines avec justesse.";
    }
}
