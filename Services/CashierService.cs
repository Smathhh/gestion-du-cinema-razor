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
            .Where(s => s.DateHeureDebut >= debut && s.DateHeureDebut < fin)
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
            .Where(s => s.DateHeureDebut >= debut && s.DateHeureDebut < fin)
            .OrderBy(s => s.DateHeureDebut)
            .Select(s => new
            {
                s.Id,
                Heure = s.DateHeureDebut.ToString("HH:mm"),
                FilmTitre = s.Film != null ? s.Film.Titre : "Film",
                SalleNom = s.Salle != null ? s.Salle.Nom : "Salle",
                Capacite = s.Salle != null ? s.Salle.Sieges.Count : 0,
                Vendus = _db.Reservations
                    .Where(r => r.SeanceId == s.Id)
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

        var seanceExiste = await _db.Seances
            .AsNoTracking()
            .AnyAsync(s => s.Id == seanceId);

        if (!seanceExiste) return 0m;

        var prixUnitaire = await _db.Tarifs
            .AsNoTracking()
            .OrderBy(t => t.Id)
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

        await using var tx = await _db.Database.BeginTransactionAsync();

        var dejaPris = await _db.Reservations
            .Where(r => r.SeanceId == vente.SeanceId)
            .SelectMany(r => r.Sieges)
            .AnyAsync(rs => siegeIds.Contains(rs.SiegeId));

        if (dejaPris)
            return new ResultatVente(false, null, 0m, "Un ou plusieurs sièges sont déjà vendus.");

        var verrouActifAutre = await _db.Set<SiegeVerrou>()
            .AnyAsync(v => v.SeanceId == vente.SeanceId
                && siegeIds.Contains(v.SiegeId)
                && v.UserId != caissierId
                && v.ExpireLe > DateTime.UtcNow);

        if (verrouActifAutre)
            return new ResultatVente(false, null, 0m, "Un ou plusieurs sièges sont verrouillés par un autre utilisateur.");

        var montant = await CalculerMontantAsync(vente.SeanceId, siegeIds);
        var prixSiege = siegeIds.Count > 0 ? montant / siegeIds.Count : 0m;

        var reservation = new Reservation
        {
            SeanceId = vente.SeanceId,
            UserId = caissierId,
            DateReservation = DateTime.UtcNow,
            Sieges = siegeIds.Select(id => new ReservationSiege
            {
                SiegeId = id,
                Prix = prixSiege
            }).ToList()
        };

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();

        var billets = siegeIds.Select(_ => new Billet
        {
            ReservationId = reservation.Id
        }).ToList();

        _db.Billets.AddRange(billets);
        await _db.SaveChangesAsync();

        await _bookingService.LibererVerrousUtilisateurAsync(vente.SeanceId, caissierId);

        await _auditService.LogAsync(
            "VENTE_GUICHET",
            $"EstGuichet=true | Réservation #{reservation.Id} | {siegeIds.Count} sièges | {montant:0.00} MAD | {vente.ModePaiement}",
            caissierId);

        await tx.CommitAsync();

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

        return new ResultatVente(true, reservation.Id, montant, null, billets);
    }
}
