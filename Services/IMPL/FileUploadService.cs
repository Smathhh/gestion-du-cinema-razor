using CineManager.Services.Interface;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace CineManager.Services.IMPL
{
    public class FileUploadService : IFileUploadService
    {
        private readonly IWebHostEnvironment _env;
        private readonly IFileValidator _validator;

        public FileUploadService(IWebHostEnvironment env, IFileValidator validator)
        {
            _env = env;
            _validator = validator;
        }

        public string GenererNomUnique(string extension)
        {
            return $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        }

        public async Task<string> SauvegarderAfficheAsync(IFormFile fichier)
        {
            if (fichier is null || fichier.Length == 0)
                throw new InvalidOperationException("Fichier vide.");

            if (!_validator.EstExtensionAutorisee(fichier.FileName))
                throw new InvalidOperationException("Extension non autorisée (.jpg, .png, .webp uniquement).");

            if (!_validator.EstTailleAutorisee(fichier.Length))
                throw new InvalidOperationException("La taille du fichier dépasse la limite de 2 Mo.");

            using (var stream = fichier.OpenReadStream())
            {
                if (!_validator.ContientSignatureImageValide(stream))
                    throw new InvalidOperationException("Le contenu du fichier ne correspond pas à une image valide.");
            }

            string webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
                ? Path.Combine(_env.ContentRootPath, "wwwroot")
                : _env.WebRootPath;
            string dossierRelatif = Path.Combine("uploads", "affiches");
            string dossierComplet = Path.Combine(webRoot, dossierRelatif);
            Directory.CreateDirectory(dossierComplet);

            string nomFichier = GenererNomUnique(Path.GetExtension(fichier.FileName));
            string cheminComplet = Path.Combine(dossierComplet, nomFichier);

            using (var fileStream = new FileStream(cheminComplet, FileMode.Create))
            {
                await fichier.CopyToAsync(fileStream);
            }

            return $"/uploads/affiches/{nomFichier}";
        }

        public void SupprimerAffiche(string? url)
        {
            if (string.IsNullOrWhiteSpace(url) || !url.StartsWith("/uploads/affiches/"))
                return;

            string webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
                ? Path.Combine(_env.ContentRootPath, "wwwroot")
                : _env.WebRootPath;
            string cheminComplet = Path.Combine(webRoot, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(cheminComplet))
            {
                File.Delete(cheminComplet);
            }
        }
    }
}