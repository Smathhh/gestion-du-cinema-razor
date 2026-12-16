namespace CineManager.Services;

public interface IAfficheService
{
    Task<(bool ok, string? url, string? erreur)> EnregistrerAsync(IFormFile fichier);
    void Supprimer(string? url);
}

public class AfficheService : IAfficheService
{
    private static readonly string[] Extensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long TailleMax = 2 * 1024 * 1024;   // 2 Mo
    private readonly IWebHostEnvironment _env;
    public AfficheService(IWebHostEnvironment env) => _env = env;

    public async Task<(bool ok, string? url, string? erreur)> EnregistrerAsync(IFormFile fichier)
    {
        if (fichier is null || fichier.Length == 0) return (false, null, "Fichier vide.");
        if (fichier.Length > TailleMax) return (false, null, "Image trop lourde (2 Mo maximum).");

        var ext = Path.GetExtension(fichier.FileName).ToLowerInvariant();
        if (!Extensions.Contains(ext))
            return (false, null, "Format non autorisé (.jpg, .png, .webp).");

        var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
            ? Path.Combine(_env.ContentRootPath, "wwwroot")
            : _env.WebRootPath;
        var dossier = Path.Combine(webRoot, "uploads", "affiches");
        Directory.CreateDirectory(dossier);

        var nom = $"{Guid.NewGuid():N}{ext}";   // nom généré : on ignore celui de l'utilisateur
        await using var stream = File.Create(Path.Combine(dossier, nom));
        await fichier.CopyToAsync(stream);

        return (true, $"/uploads/affiches/{nom}", null);
    }

    public void Supprimer(string? url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/affiches/")) return;
        var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
            ? Path.Combine(_env.ContentRootPath, "wwwroot")
            : _env.WebRootPath;
        var chemin = Path.Combine(webRoot, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(chemin)) File.Delete(chemin);
    }
}