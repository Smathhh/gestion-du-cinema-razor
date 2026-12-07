using Microsoft.AspNetCore.Http;

namespace CineManager.Services.Interface
{
    public interface IFileUploadService
    {
        Task<string> SauvegarderAfficheAsync(IFormFile fichier);
        void SupprimerAffiche(string? url);
        string GenererNomUnique(string extension);
    }
}