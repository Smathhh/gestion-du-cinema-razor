using CineManager.Data;
using CineManager.dtos;
using CineManager.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Services;

public class TicketValidationService : ITicketValidationService
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _auditService;

    public TicketValidationService(ApplicationDbContext db, IAuditService auditService)
    {
        _db = db;
        _auditService = auditService;
    }

    public async Task<ResultatValidation> ValiderParReferenceAsync(string reference, string caissierId)
    {
        var refClean = (reference ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(refClean))
            return new ResultatValidation(StatutValidation.Inconnu, "Référence vide.");

        var billet = await ChargerBilletQuery()
            .FirstOrDefaultAsync(b => b.Reference == refClean);

        return await TraiterValidationAsync(billet, caissierId, $"REF:{refClean}");
    }

    public async Task<ResultatValidation> ValiderParIdAsync(int billetId, string caissierId)
    {
        var billet = await ChargerBilletQuery()
            .FirstOrDefaultAsync(b => b.Id == billetId);

        return await TraiterValidationAsync(billet, caissierId, $"ID:{billetId}");
    }

    public async Task<List<TicketDto>> RechercherParNomAsync(string nom)
    {
        var terme = (nom ?? string.Empty).Trim().ToLower();
        if (string.IsNullOrWhiteSpace(terme)) return [];

        return await ChargerBilletQuery()
            .AsNoTracking()
            .Where(b => b.Reservation != null && b.Reservation.User != null &&
                ((b.Reservation.User.UserName != null && b.Reservation.User.UserName.ToLower().Contains(terme)) ||
                 (b.Reservation.User.Email != null && b.Reservation.User.Email.ToLower().Contains(terme))))
            .OrderByDescending(b => b.Id)
            .Take(30)
            .Select(b => MapToDto(b))
            .ToListAsync();
    }

    private IQueryable<Billet> ChargerBilletQuery()
    {
        return _db.Billets
            .Include(b => b.Reservation!)
                .ThenInclude(r => r.User)
            .Include(b => b.Reservation!)
                .ThenInclude(r => r.Seance!)
                    .ThenInclude(s => s.Film)
            .Include(b => b.Reservation!)
                .ThenInclude(r => r.Seance!)
                    .ThenInclude(s => s.Salle);
    }

    private async Task<ResultatValidation> TraiterValidationAsync(Billet? billet, string caissierId, string source)
    {
        if (billet == null)
        {
            await _auditService.LogAsync("CONTROLE_BILLET", $"Inconnu ({source})", caissierId);
            return new ResultatValidation(StatutValidation.Inconnu, "Billet introuvable.");
        }

        var dto = MapToDto(billet);
        var seance = billet.Reservation?.Seance;

        if (seance == null || seance.EstAnnulee)
        {
            await _auditService.LogAsync("CONTROLE_BILLET", $"Annule ({source})", caissierId);
            return new ResultatValidation(StatutValidation.Annule, "Séance ou réservation annulée.", dto);
        }

        if (seance.DateHeureDebut.Date != DateTime.Today)
        {
            await _auditService.LogAsync("CONTROLE_BILLET", $"SeanceNonConcernee ({source})", caissierId);
            return new ResultatValidation(StatutValidation.SeanceNonConcernee, "Billet non concerné par la journée en cours.", dto);
        }

        if (billet.DateValidation.HasValue)
        {
            await _auditService.LogAsync("CONTROLE_BILLET", $"DejaUtilise ({source})", caissierId);
            return new ResultatValidation(StatutValidation.DejaUtilise, $"Billet déjà validé le {billet.DateValidation:dd/MM/yyyy HH:mm}.", dto);
        }

        billet.DateValidation = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _auditService.LogAsync("CONTROLE_BILLET", $"Valide ({source}) - Billet #{billet.Id}", caissierId);
        return new ResultatValidation(StatutValidation.Valide, "Billet validé avec succès.", MapToDto(billet));
    }

    private static TicketDto MapToDto(Billet b) => new(
        b.Id,
        b.Reference ?? $"BILLET-{b.Id}",
        b.Reservation?.User?.UserName ?? b.Reservation?.User?.Email ?? "Guichet",
        b.Reservation?.Seance?.Film?.Titre ?? "Film",
        b.Reservation?.Seance?.Salle?.Nom ?? "Salle",
        b.Reservation?.Seance?.DateHeureDebut ?? DateTime.MinValue,
        b.DateValidation.HasValue,
        b.DateValidation);
}
