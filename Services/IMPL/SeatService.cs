using CineManager.Data;
using CineManager.dtos;
using CineManager.Models.Entities;
using CineManager.Models.Enums;
using CineManager.Services.Interface;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Services.IMPL;

public class SeatService : ISeatService
{
    private readonly ApplicationDbContext _context;

    public SeatService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SeatMapDto> GetSeatMapAsync(int seanceId)
    {
        var seance = await _context.Seances
            .AsNoTracking()
            .Include(s => s.Film)
            .Include(s => s.Salle)
            .FirstOrDefaultAsync(s => s.Id == seanceId);

        if (seance is null)
        {
            return new SeatMapDto
            {
                SeanceId = seanceId,
                MaxSiegesParReservation = 8,
                Sieges = []
            };
        }

        var siegesSalle = await _context.Sieges
            .AsNoTracking()
            .Where(s => s.SalleId == seance.SalleId)
            .OrderBy(s => s.Rangee)
            .ThenBy(s => s.Numero)
            .ToListAsync();

        var siegesOccupesIds = await _context.Reservations
            .AsNoTracking()
            .Where(r => r.SeanceId == seanceId && r.Statut != StatutReservation.Annulee)
            .SelectMany(r => r.Sieges.Select(rs => rs.SiegeId))
            .Distinct()
            .ToListAsync();

        var now = DateTime.UtcNow;
        var siegesVerrouillesIds = await _context.Set<SiegeVerrou>()
            .AsNoTracking()
            .Where(v => v.SeanceId == seanceId && v.ExpireLe > now)
            .Select(v => v.SiegeId)
            .Distinct()
            .ToListAsync();

        var tarif = await _context.Tarifs
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.TypeSalle == seance.Salle.Type && t.TypeSeance == seance.Type);

        var prixBase = tarif?.Prix ?? 0m;
        var occupesSet = siegesOccupesIds.ToHashSet();
        var verrouillesSet = siegesVerrouillesIds.ToHashSet();

        var siegesDto = siegesSalle.Select(s =>
        {
            // Adapte `estVip` selon la propriété réelle de ton entité Siege (ex. Type ou EstVip)
            var estVip = false;

            EtatSiege etat = occupesSet.Contains(s.Id)
                ? EtatSiege.Occupe
                : verrouillesSet.Contains(s.Id)
                    ? EtatSiege.Verrouille
                    : estVip
                        ? EtatSiege.Vip
                        : EtatSiege.Libre;

            var prix = estVip ? prixBase * 1.25m : prixBase;

            return new SiegeDto
            {
                Id = s.Id,
                Rangee = s.Rangee,
                Numero = s.Numero,
                EstVip = estVip,
                Etat = etat,
                Prix = Math.Round(prix, 2)
            };
        }).ToList();

        return new SeatMapDto
        {
            SeanceId = seance.Id,
            FilmTitre = seance.Film?.Titre ?? string.Empty,
            SalleNom = seance.Salle?.Nom ?? string.Empty,
            DateDebut = seance.DateHeureDebut,
            MaxSiegesParReservation = 8,
            Sieges = siegesDto
        };
    }

    public async Task<bool> EstSiegeDisponibleAsync(int seanceId, int siegeId)
    {
        var estOccupe = await _context.Reservations
            .AsNoTracking()
            .AnyAsync(r => r.SeanceId == seanceId
                        && r.Statut != StatutReservation.Annulee
                        && r.Sieges.Any(rs => rs.SiegeId == siegeId));

        if (estOccupe)
            return false;

        var now = DateTime.UtcNow;
        var estVerrouille = await _context.Set<SiegeVerrou>()
            .AsNoTracking()
            .AnyAsync(v => v.SeanceId == seanceId
                         && v.SiegeId == siegeId
                         && v.ExpireLe > now);

        return !estVerrouille;
    }
}