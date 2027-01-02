using System.Security.Cryptography;
using CineManager.Data;
using CineManager.dtos;
using CineManager.DTOs;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Services;

public class CashierService : ICashierService
{
    private readonly ApplicationDbContext _db;
    private readonly IBookingService _bookingService;
    private readonly IAuditService _auditService;
    private readonly ITicketMailer? _ticketMailer;

    public CashierService(
        ApplicationDbContext db,
        IBookingService bookingService,
        IAuditService auditService,
        ITicketMailer? ticketMailer = null)
    {
        _db = db;
        _bookingService = bookingService;
        _auditService = auditService;
        _ticketMailer = ticketMailer;
    }

    public async Task<List<SeanceDuJourDto>> GetSeancesDuJourAsync()
    {
        var debut = DateTime.Today;
        var fin = debut.AddDays(1);

        return await _db.Seances
            .AsNoTracking()
            .Where(s => !s.EstAnnulee && s.DateHeureDebut >= debut && s.DateHeureDebut < fin)
            .OrderBy(s => s.DateHeureDebut)
            .Select(s => new SeanceDuJourDto(
                s.Id,
                s.Film != null ? s.Film.Titre : "Film",
                s.Salle != null ? s.Salle.Nom : "Salle",
                s.DateHeureDebut,
                s.Salle != null ? s.Salle.Sieges.Count - s.SiegesReserves.Count : 0))
            .ToListAsync();
    }

    public async Task<List<RemplissageDto>> GetRemplissageAsync(DateTime jour)
    {
        var debut = jour.Date;
        var fin = debut.AddDays(1);

        var seances = await _db.Seances
            .AsNoTracking()
            .Where(s => !s.EstAnnulee && s.DateHeureDebut >= debut && s.DateHeureDebut < fin)
            .OrderBy(s => s.DateHeureDebut)
            .Select(s => new
            {
                s.Id,
                Heure = s.DateHeureDebut.ToString("HH:mm"),
                FilmTitre = s.Film != null ? s.Film.Titre : "Film",
                SalleNom = s.Salle != null ? s.Salle.Nom : "Salle",
                Capacite = s.Salle != null ? s.Salle.Sieges.Count : 0,
                Vendus = _db.Reservations
                    .Where(r => r.SeanceId == s.Id && r.Statut != StatutReservation.Annulee)
                    .SelectMany(r => r.Sieges)
                    .Count()
            })
            .ToListAsync();

        return seances.Select(s =>
        {
            var pct = s.Capacite > 0
                ? Math.Round((double)s.Vendus * 100.0 / s.Capacite, 1)
                : 0.0;

            return new RemplissageDto
            {
                SeanceId = s.Id,
                Seance = $"{s.Heure} - {s.FilmTitre} ({s.SalleNom})",
                Vendus = s.Vendus,
                Capacite = s.Capacite,
                Pourcentage = pct
            };
        }).ToList();
    }

    public async Task<decimal> CalculerMontantAsync(int seanceId, IEnumerable<int> siegeIds)
    {
        var ids = siegeIds.Distinct().ToList();
        if (ids.Count == 0) return 0m;

        var seance = await _db.Seances
            .AsNoTracking()
            .Include(s => s.Salle)
            .FirstOrDefaultAsync(s => s.Id == seanceId);

        if (seance is null) return 0m;

        var prixUnitaire = await _db.Tarifs
            .AsNoTracking()
            .Where(t => t.TypeSalle == seance.Salle.Type && t.TypeSeance == seance.Type)
            .Select(t => (decimal?)t.Prix)
            .FirstOrDefaultAsync()
            ?? 50.00m;

        return prixUnitaire * ids.Count;
    }

    public async Task<ResultatVente> VendreAsync(VenteGuichetDto vente, string caissierId)
    {
        var siegeIds = vente.SiegeIds.Distinct().ToList();
        if (siegeIds.Count == 0)
            return new ResultatVente(false, null, 0m, "Aucun siège sélectionné.");

        var now = DateTime.UtcNow;
        await using var tx = await _db.Database.BeginTransactionAsync();

        var seance = await _db.Seances
            .Include(s => s.Salle)
            .Include(s => s.Film)
            .FirstOrDefaultAsync(s => s.Id == vente.SeanceId && !s.EstAnnulee);

        if (seance is null)
            return new ResultatVente(false, null, 0m, "Séance introuvable ou annulée.");

        var dejaPris = await _db.ReservationSieges
            .AnyAsync(rs => rs.SeanceId == vente.SeanceId && siegeIds.Contains(rs.SiegeId));

        if (dejaPris)
            return new ResultatVente(false, null, 0m, "Un ou plusieurs sièges sont déjà vendus.");

        var verrouActifAutre = await _db.SiegesVerrous
            .AnyAsync(v => v.SeanceId == vente.SeanceId
                && siegeIds.Contains(v.SiegeId)
                && v.UserId != caissierId
                && v.ExpireLe > now);

        if (verrouActifAutre)
            return new ResultatVente(false, null, 0m, "Un ou plusieurs sièges sont verrouillés par un autre utilisateur.");

        var sousTotal = await CalculerMontantAsync(vente.SeanceId, siegeIds);
        var remise = 0m;

        if (!string.IsNullOrWhiteSpace(vente.CodePromo))
        {
            var codeNorm = vente.CodePromo.Trim().ToUpperInvariant();
            var promo = await _db.CodesPromo.FirstOrDefaultAsync(c =>
                c.Code.ToUpper() == codeNorm && c.EstActif && c.DateExpiration >= now && c.Utilisations < c.UtilisationsMax);
            if (promo is not null)
            {
                remise = Math.Round(sousTotal * (promo.PourcentageRemise / 100m), 2);
                promo.Utilisations++;
            }
        }

        var montantFinal = Math.Max(0m, sousTotal - remise);
        var prixSiege = siegeIds.Count > 0 ? Math.Round(sousTotal / siegeIds.Count, 2) : 0m;

        string? clientUserId = null;
        if (!string.IsNullOrWhiteSpace(vente.EmailClient))
        {
            clientUserId = await _db.Users
                .AsNoTracking()
                .Where(u => u.Email == vente.EmailClient.Trim())
                .Select(u => u.Id)
                .FirstOrDefaultAsync();
        }

        var reservation = new Reservation
        {
            SeanceId = vente.SeanceId,
            UserId = clientUserId,
            CaissierId = caissierId,
            VenteGuichet = true,
            DateReservation = now,
            MontantTotal = montantFinal,
            MontantRemise = remise,
            Statut = StatutReservation.Payee,
            Sieges = siegeIds.Select(id => new ReservationSiege
            {
                SeanceId = vente.SeanceId,
                SiegeId = id,
                Prix = prixSiege
            }).ToList(),
            Billet = new Billet
            {
                Reference = $"CM-{now:yyyyMMdd}-{RandomNumberGenerator.GetHexString(6)}",
                EstUtilise = false
            }
        };

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();

        await _bookingService.LibererVerrousUtilisateurAsync(vente.SeanceId, caissierId);

        await _auditService.LogAsync(
            "VENTE_GUICHET",
            $"Réservation #{reservation.Id} | {siegeIds.Count} siège(s) | {montantFinal:0.00} MAD | {vente.ModePaiement}",
            caissierId);

        await tx.CommitAsync();

        var billets = reservation.Billet is not null ? new List<Billet> { reservation.Billet } : new List<Billet>();

        if (!string.IsNullOrWhiteSpace(vente.EmailClient) && _ticketMailer != null)
        {
            reservation = await _db.Reservations
                .Include(r => r.User)
                .Include(r => r.Sieges).ThenInclude(rs => rs.Siege)
                .Include(r => r.Seance).ThenInclude(s => s.Film)
                .Include(r => r.Seance).ThenInclude(s => s.Salle)
                .FirstAsync(r => r.Id == reservation.Id);

            await _ticketMailer.EnvoyerConfirmationAsync(reservation, billets);
        }

        return new ResultatVente(true, reservation.Id, montantFinal, null, billets);
    }
}
