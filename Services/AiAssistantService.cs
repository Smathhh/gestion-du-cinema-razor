using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Services;

public class AiAssistantService : IAiAssistantService
{
    private readonly ApplicationDbContext _db;
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<AiAssistantService> _logger;

    public AiAssistantService(
        ApplicationDbContext db,
        HttpClient http,
        IConfiguration config,
        ILogger<AiAssistantService> logger)
    {
        _db = db;
        _http = http;
        _config = config;
        _logger = logger;
        _http.Timeout = TimeSpan.FromSeconds(5);
    }

    public async Task<AiAssistantReply> AskAsync(string question, CancellationToken ct = default)
    {
        var q = (question ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(q))
            return new AiAssistantReply("Posez-moi une question sur les films à l'affiche, les séances, les tarifs en MAD ou la carte de fidélité !", "local");

        var now = DateTime.Now;
        var films = await _db.Films.AsNoTracking().Where(f => f.EstALAffiche).OrderBy(f => f.Titre).ToListAsync(ct);
        var seances = await _db.Seances.AsNoTracking()
            .Include(s => s.Film).Include(s => s.Salle)
            .Where(s => !s.EstAnnulee && s.DateHeureDebut >= now && s.DateHeureDebut <= now.AddDays(7))
            .OrderBy(s => s.DateHeureDebut)
            .Take(25)
            .ToListAsync(ct);
        var tarifs = await _db.Tarifs.AsNoTracking().OrderBy(t => t.TypeSalle).ThenBy(t => t.TypeSeance).ToListAsync(ct);
        var happyHours = await _db.HappyHours.AsNoTracking().Where(h => h.EstActif).ToListAsync(ct);

        var apiKey = _config["Ai:ApiKey"] ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var llmAnswer = await TryCallGeminiAsync(apiKey, q, films, seances, tarifs, happyHours, ct);
            if (!string.IsNullOrWhiteSpace(llmAnswer))
                return new AiAssistantReply(llmAnswer, "gemini");
        }

        // BNF10 : réponse locale instantanée et fiable basée sur les données réelles de la BD
        var fallback = BuildLocalAnswer(q, films, seances, tarifs, happyHours);
        return new AiAssistantReply(fallback, "local");
    }

    private async Task<string?> TryCallGeminiAsync(
        string apiKey,
        string question,
        List<Film> films,
        List<Seance> seances,
        List<Tarif> tarifs,
        List<HappyHour> happyHours,
        CancellationToken ct)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(5));

            var contextSb = new StringBuilder();
            contextSb.AppendLine("Tu es CinéBot, l'assistant virtuel officiel du cinéma CineManager. Réponds en français, de manière concise et exacte, uniquement à partir des données réelles ci-dessous. N'invente aucun horaire.");
            contextSb.AppendLine("Films à l'affiche : " + string.Join(", ", films.Select(f => $"{f.Titre} ({f.Genre}, {f.DureeMinutes} min, {f.ClassificationAge})")));
            contextSb.AppendLine("Tarifs : " + string.Join(", ", tarifs.Select(t => $"{t.TypeSalle} {t.TypeSeance}: {t.Prix:0.00} MAD")));
            if (happyHours.Count > 0)
                contextSb.AppendLine("Happy Hour : " + string.Join(", ", happyHours.Select(h => $"{h.HeureDebut:hh\\:mm}-{h.HeureFin:hh\\:mm} (-{h.PourcentageRemise:0}%)")));
            contextSb.AppendLine("Prochaines séances :");
            foreach (var s in seances.Take(15))
                contextSb.AppendLine($"- {s.DateHeureDebut:dd/MM HH:mm} | {s.Film.Titre} | {s.Salle.Nom} ({s.Salle.Type}) | {s.Type}");

            var payload = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = $"{contextSb}\n\nQuestion client : {question}" } } }
                }
            };

            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent?key={apiKey}";
            var res = await _http.PostAsJsonAsync(url, payload, cts.Token);
            if (!res.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(cts.Token));
            return doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString()?.Trim();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or KeyNotFoundException)
        {
            _logger.LogWarning(ex, "Fallback CinéBot local activé (API IA indisponible ou timeout > 5s).");
            return null;
        }
    }

    private static string BuildLocalAnswer(
        string question,
        List<Film> films,
        List<Seance> seances,
        List<Tarif> tarifs,
        List<HappyHour> happyHours)
    {
        var q = question.ToLowerInvariant();

        if (q.Contains("bonjour") || q.Contains("salut") || q.Contains("bonsoir") || q.Contains("hello"))
            return $"Bonjour ! Je suis CinéBot. Actuellement, {films.Count} film(s) sont à l'affiche et {seances.Count} séance(s) sont programmées cette semaine. Que souhaitez-vous savoir ?";

        if (q.Contains("tarif") || q.Contains("prix") || q.Contains("vip") || q.Contains("combien") || q.Contains("happy hour") || q.Contains("promo"))
        {
            var sb = new StringBuilder("Voici nos tarifs actuels :\n");
            foreach (var t in tarifs)
                sb.AppendLine($"• {t.TypeSalle} ({t.TypeSeance}) : {t.Prix:0.00} MAD");
            if (happyHours.Count > 0)
            {
                var h = happyHours.First();
                sb.AppendLine($"Happy Hour actif : -{h.PourcentageRemise:0}% entre {h.HeureDebut:hh\\:mm} et {h.HeureFin:hh\\:mm}.");
            }
            sb.Append("Des codes promo comme EMSI10 peuvent aussi être saisis lors du paiement.");
            return sb.ToString();
        }

        if (q.Contains("fidél") || q.Contains("fidel") || q.Contains("point") || q.Contains("cadeau") || q.Contains("carte"))
            return "Avec la carte de fidélité CineManager : 1 point par 10 MAD dépensés (niveaux Bronze, Argent, Or). À 50 points, vous obtenez 1 place offerte (70 MAD). La carte donne aussi accès à l'annulation avant la séance et aux avant-premières !";

        if (q.Contains("ce soir") || q.Contains("aujourd") || q.Contains("horaire") || q.Contains("séance") || q.Contains("seance") || q.Contains("passe"))
        {
            var today = seances.Where(s => s.DateHeureDebut.Date == DateTime.Today).ToList();
            var list = today.Count > 0 ? today : seances.Take(6).ToList();
            if (list.Count == 0)
                return "Aucune séance n'est programmée dans les prochains jours. Consultez le catalogue pour suivre les prochaines annonces.";

            var label = today.Count > 0 ? "Séances d'aujourd'hui :" : "Prochaines séances programmées :";
            var sb = new StringBuilder(label + "\n");
            foreach (var s in list.Take(6))
                sb.AppendLine($"• {s.DateHeureDebut:dd/MM HH:mm} — {s.Film.Titre} ({s.Salle.Nom}, {s.Salle.Type})");
            return sb.ToString();
        }

        if (q.Contains("enfant") || q.Contains("famille") || q.Contains("animation"))
        {
            var kids = films.Where(f =>
                f.ClassificationAge.Contains("Tout", StringComparison.OrdinalIgnoreCase) ||
                f.Genre.Contains("Animation", StringComparison.OrdinalIgnoreCase)).ToList();
            if (kids.Count > 0)
                return "Pour une sortie en famille, je vous conseille : " + string.Join(", ", kids.Select(f => $"{f.Titre} ({f.DureeMinutes} min)")) + ".";
        }

        // Recherche par genre ou titre mentionné
        var matched = films.Where(f =>
            (!string.IsNullOrWhiteSpace(f.Genre) && q.Contains(f.Genre.ToLowerInvariant())) ||
            q.Contains(f.Titre.ToLowerInvariant())).ToList();

        if (matched.Count > 0)
        {
            var sb = new StringBuilder("Voici ce que j'ai trouvé à l'affiche :\n");
            foreach (var f in matched.Take(3))
            {
                var nextS = seances.FirstOrDefault(s => s.FilmId == f.Id);
                var horaire = nextS is not null ? $" — prochaine séance : {nextS.DateHeureDebut:dd/MM à HH:mm} ({nextS.Salle.Nom})" : "";
                sb.AppendLine($"• {f.Titre} ({f.Genre}, {f.DureeMinutes} min){horaire}");
            }
            return sb.ToString();
        }

        var topTitles = string.Join(", ", films.Take(5).Select(f => f.Titre));
        return $"À l'affiche en ce moment : {topTitles}. Vous pouvez me demander « Quels films passent ce soir ? », « Tarifs salle VIP » ou « Conseille-moi un film d'action ».";
    }
}
