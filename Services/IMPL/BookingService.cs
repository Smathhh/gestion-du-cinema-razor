using System.Security.Cryptography;
using CineManager.Data;
using CineManager.dtos;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Services.IMPL;

public class BookingService : IBookingService
{
    private readonly ApplicationDbContext _context;

    public BookingService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<(bool Ok, string? Error, DateTime? ExpireLe)> VerrouillerSiegesAsync(
        int seanceId,
        IReadOnlyCollection<int> siegeIds,
        string userId,
        int dureeMinutes = 10)
    {
        var ids = siegeIds.Distinct().ToList();
        if (ids.Count == 0)
            return (false, "Aucun siège sélectionné.", null);

        if (ids.Count > 8)
            return (false, "Maximum 8 sièges par réservation.", null);

        var now = DateTime.UtcNow;
        var expireLe = now.AddMinutes(dureeMinutes);

        await using var tx = await _context.Database.BeginTransactionAsync();

        var seanceExiste = await _context.Seances.AsNoTracking().AnyAsync(s => s.Id == seanceId && !s.EstAnnulee);
        if (!seanceExiste)
            return (false, "Séance introuvable ou annulée.", null);

        var dejaReserves = await _context.Reservations
            .AsNoTracking()
            .Where(r => r.SeanceId == seanceId && r.Statut != StatutReservation.Annulee)
            .SelectMany(r => r.Sieges.Select(rs => rs.SiegeId))
            .AnyAsync(id => ids.Contains(id));

        if (dejaReserves)
            return (false, "Un ou plusieurs sièges sont déjà réservés.", null);

        var verrouillesParAutre = await _context.SiegesVerrous
            .AsNoTracking()
            .AnyAsync(v => v.SeanceId == seanceId
                         && ids.Contains(v.SiegeId)
                         && v.ExpireLe > now
                         && v.UserId != userId);

        if (verrouillesParAutre)
            return (false, "Un ou plusieurs sièges sont temporairement verrouillés par un autre client.", null);

        var anciensVerrous = await _context.SiegesVerrous
            .Where(v => v.SeanceId == seanceId && v.UserId == userId)
            .ToListAsync();

        _context.SiegesVerrous.RemoveRange(anciensVerrous);

        foreach (var siegeId in ids)
        {
            _context.SiegesVerrous.Add(new SiegeVerrou
            {
                SeanceId = seanceId,
                SiegeId = siegeId,
                UserId = userId,
                ExpireLe = expireLe
            });
        }

        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        return (true, null, expireLe);
    }

    public async Task LibererVerrousUtilisateurAsync(int seanceId, string userId)
    {
        var verrous = await _context.SiegesVerrous
            .Where(v => v.SeanceId == seanceId && v.UserId == userId)
            .ToListAsync();

        if (verrous.Count == 0)
            return;

        _context.SiegesVerrous.RemoveRange(verrous);
        await _context.SaveChangesAsync();
    }

    public async Task<(bool Ok, string? Error, BookingConfirmationDto? Confirmation)> ConfirmerReservationAsync(
        int seanceId,
        IReadOnlyCollection<int> siegeIds,
        string? userId,
        string? codePromo = null,
        bool venteGuichet = false,
        string? caissierId = null,
        string? codeBonCadeau = null)
    {
        var ids = siegeIds.Distinct().ToList();
        if (ids.Count == 0)
            return (false, "Aucun siège sélectionné.", null);

        if (ids.Count > 8)
            return (false, "Maximum 8 sièges par réservation.", null);

        var now = DateTime.UtcNow;
        await using var tx = await _context.Database.BeginTransactionAsync();

        var seance = await _context.Seances
            .Include(s => s.Film)
            .Include(s => s.Salle)
            .FirstOrDefaultAsync(s => s.Id == seanceId && !s.EstAnnulee);

        if (seance is null)
            return (false, "Séance introuvable ou annulée.", null);

        // BF25 : séances événements réservées aux titulaires d'une carte de fidélité
        if (seance.Type == TypeSeance.Evenement && !venteGuichet && !string.IsNullOrWhiteSpace(userId))
        {
            var hasCard = await _context.CartesFidelite.AsNoTracking().AnyAsync(c => c.UserId == userId);
            if (!hasCard)
                return (false, "Cette séance événement est réservée aux titulaires d'une carte de fidélité.", null);
        }

        var sieges = await _context.Sieges
            .AsNoTracking()
            .Where(s => s.SalleId == seance.SalleId && ids.Contains(s.Id))
            .OrderBy(s => s.Rangee)
            .ThenBy(s => s.Numero)
            .ToListAsync();

        if (sieges.Count != ids.Count)
            return (false, "Certains sièges n'appartiennent pas à cette salle.", null);

        var dejaReserves = await _context.Reservations
            .AsNoTracking()
            .Where(r => r.SeanceId == seanceId && r.Statut != StatutReservation.Annulee)
            .SelectMany(r => r.Sieges.Select(rs => rs.SiegeId))
            .AnyAsync(id => ids.Contains(id));

        if (dejaReserves)
            return (false, "Un ou plusieurs sièges viennent d'être réservés.", null);

        if (!string.IsNullOrWhiteSpace(userId))
        {
            var verrouillesParAutre = await _context.SiegesVerrous
                .AsNoTracking()
                .AnyAsync(v => v.SeanceId == seanceId
                             && ids.Contains(v.SiegeId)
                             && v.ExpireLe > now
                             && v.UserId != userId);

            if (verrouillesParAutre)
                return (false, "Un ou plusieurs sièges sont verrouillés par un autre utilisateur.", null);
        }

        var tarif = await _context.Tarifs
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.TypeSalle == seance.Salle.Type && t.TypeSeance == seance.Type);

        var prixBase = tarif?.Prix ?? 50m;
        var lignes = sieges.Select(s => new ReservationSiege
        {
            SeanceId = seanceId,
            SiegeId = s.Id,
            Prix = Math.Round(prixBase, 2)
        }).ToList();

        var sousTotal = lignes.Sum(l => l.Prix);
        decimal remise = 0m;

        // BF24 : Happy Hour automatique selon l'heure de la séance
        var heureSeance = seance.DateHeureDebut.TimeOfDay;
        var happyHour = await _context.HappyHours
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.EstActif && heureSeance >= h.HeureDebut && heureSeance <= h.HeureFin);

        if (happyHour is not null)
            remise += Math.Round(sousTotal * (happyHour.PourcentageRemise / 100m), 2);

        // BF24 : Code promo en base de données
        if (!string.IsNullOrWhiteSpace(codePromo))
        {
            var codeNorm = codePromo.Trim().ToUpperInvariant();
            var promo = await _context.CodesPromo.FirstOrDefaultAsync(c =>
                c.Code.ToUpper() == codeNorm && c.EstActif && c.DateExpiration >= now && c.Utilisations < c.UtilisationsMax);

            if (promo is not null)
            {
                remise += Math.Round(sousTotal * (promo.PourcentageRemise / 100m), 2);
                promo.Utilisations++;
            }
        }

        // BF30 : Bon cadeau en base de données
        if (!string.IsNullOrWhiteSpace(codeBonCadeau))
        {
            var bonNorm = codeBonCadeau.Trim().ToUpperInvariant();
            var bon = await _context.BonsCadeaux.FirstOrDefaultAsync(b =>
                b.Code.ToUpper() == bonNorm && !b.EstUtilise && b.DateExpiration >= now);

            if (bon is null)
                return (false, "Code bon cadeau invalide, expiré ou déjà utilisé.", null);

            remise += bon.Montant;
            bon.EstUtilise = true;
        }

        var total = Math.Max(0m, sousTotal - remise);

        var reservation = new Reservation
        {
            UserId = userId,
            SeanceId = seanceId,
            DateReservation = now,
            MontantTotal = total,
            MontantRemise = Math.Min(sousTotal, remise),
            Statut = StatutReservation.Payee,
            VenteGuichet = venteGuichet,
            CaissierId = caissierId,
            Sieges = lignes
        };

        var reference = $"CM-{now:yyyyMMdd}-{RandomNumberGenerator.GetHexString(6)}";
        reservation.Billet = new Billet
        {
            Reference = reference,
            EstUtilise = false
        };

        _context.Reservations.Add(reservation);

        // BF23 : Attribution de points fidélité (1 point par 10 MAD dépensés, expiration après 12 mois)
        if (!string.IsNullOrWhiteSpace(userId) && !venteGuichet && total > 0)
        {
            var carte = await _context.CartesFidelite.FirstOrDefaultAsync(c => c.UserId == userId);
            if (carte is not null)
            {
                if (carte.DateDernierGain < now.AddMonths(-12))
                    carte.Points = 0;

                carte.Points += (int)(total / 10m);
                carte.DateDernierGain = now;
                carte.Niveau = carte.Points switch
                {
                    >= 250 => NiveauFidelite.Or,
                    >= 100 => NiveauFidelite.Argent,
                    _ => NiveauFidelite.Bronze
                };
            }
        }

        if (!string.IsNullOrWhiteSpace(userId))
        {
            var verrousUtilisateur = await _context.SiegesVerrous
                .Where(v => v.SeanceId == seanceId && v.UserId == userId && ids.Contains(v.SiegeId))
                .ToListAsync();
            _context.SiegesVerrous.RemoveRange(verrousUtilisateur);
        }

        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        var confirmation = new BookingConfirmationDto
        {
            ReservationId = reservation.Id,
            ReferenceBillet = reference,
            FilmTitre = seance.Film?.Titre ?? string.Empty,
            SalleNom = seance.Salle?.Nom ?? string.Empty,
            DateSeance = seance.DateHeureDebut,
            DateReservation = reservation.DateReservation,
            SiegesLabels = sieges.Select(s => $"{s.Rangee}{s.Numero}").ToList(),
            MontantTotal = reservation.MontantTotal,
            MontantRemise = reservation.MontantRemise,
            Statut = reservation.Statut.ToString()
        };

        return (true, null, confirmation);
    }

    public async Task<BookingConfirmationDto?> GetConfirmationAsync(int reservationId, string? userId, bool isStaff = false)
    {
        var query = _context.Reservations
            .AsNoTracking()
            .Include(r => r.Seance).ThenInclude(s => s.Film)
            .Include(r => r.Seance).ThenInclude(s => s.Salle)
            .Include(r => r.Billet)
            .Include(r => r.Sieges).ThenInclude(rs => rs.Siege)
            .Where(r => r.Id == reservationId);

        if (!isStaff)
            query = query.Where(r => r.UserId == userId);

        var r = await query.FirstOrDefaultAsync();
        if (r is null)
            return null;

        return new BookingConfirmationDto
        {
            ReservationId = r.Id,
            ReferenceBillet = r.Billet?.Reference ?? string.Empty,
            FilmTitre = r.Seance.Film?.Titre ?? string.Empty,
            SalleNom = r.Seance.Salle?.Nom ?? string.Empty,
            DateSeance = r.Seance.DateHeureDebut,
            DateReservation = r.DateReservation,
            SiegesLabels = r.Sieges.OrderBy(rs => rs.Siege.Rangee).ThenBy(rs => rs.Siege.Numero)
                .Select(rs => $"{rs.Siege.Rangee}{rs.Siege.Numero}").ToList(),
            MontantTotal = r.MontantTotal,
            MontantRemise = r.MontantRemise,
            Statut = r.Statut.ToString()
        };
    }
}
