using CineManager.Models.DTOs;

namespace CineManager.Services.Interface;

public interface ISynopsisGeneratorService
{
    Task<string> GenererAsync(string titre, string genre, CancellationToken ct);
    Task<string> ReformulerAsync(string synopsisExistant, CancellationToken ct);
    string SynopsisDeSecours(string titre, string genre);
}
