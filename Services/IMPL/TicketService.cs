using CineManager.Data;
using CineManager.Models.DTOs;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CineManager.Services.IMPL;

public class TicketService : ITicketService
{
    private readonly ApplicationDbContext _context;
    private readonly IQrCodeService _qrCodeService;

    public TicketService(ApplicationDbContext context, IQrCodeService qrCodeService)
    {
        _context = context;
        _qrCodeService = qrCodeService;
    }

    public string GenererReference()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var suffix = new char[6];
        for (int i = 0; i < suffix.Length; i++)
            suffix[i] = chars[Random.Shared.Next(chars.Length)];

        return $"CIN-{DateTime.UtcNow.Year}-{new string(suffix)}";
    }

    public async Task<List<Billet>> GenererBilletsAsync(Reservation reservation)
    {
        var billetsExistants = await _context.Billets
            .Where(b => b.ReservationId == reservation.Id)
            .ToListAsync();

        if (billetsExistants.Count > 0)
            return billetsExistants;

        // Adapte cette ligne au nom réel de la collection de sièges sur Reservation (ex. reservation.Sieges)
        // ou au compteur de places (ex. reservation.NombrePlaces).
        var nombreBillets = await _context.Set<ReservationSiege>()
            .CountAsync(rs => rs.ReservationId == reservation.Id);

        var count = Math.Max(1, nombreBillets);

        var billets = new List<Billet>();
        for (int i = 0; i < count; i++)
        {
            string reference;
            do
            {
                reference = GenererReference();
            } while (await _context.Billets.AnyAsync(b => b.Reference == reference));

            billets.Add(new Billet
            {
                ReservationId = reservation.Id,
                Reference = reference
            });
        }

        _context.Billets.AddRange(billets);
        await _context.SaveChangesAsync();
        return billets;
    }

    public async Task<TicketDto?> GetByReferenceAsync(string reference)
    {
        var billet = await LoadBilletQuery()
            .FirstOrDefaultAsync(b => b.Reference == reference);

        return billet is null ? null : MapToDto(billet);
    }

    public async Task<List<TicketDto>> GetParReservationAsync(int reservationId, string userId)
    {
        var billets = await LoadBilletQuery()
            .Where(b => b.ReservationId == reservationId && b.Reservation.UserId == userId)
            .ToListAsync();

        return billets.Select(MapToDto).ToList();
    }

    public async Task<byte[]> TelechargerPdfAsync(int billetId, string userId)
    {
        var billet = await LoadBilletQuery()
            .FirstOrDefaultAsync(b => b.Id == billetId && b.Reservation.UserId == userId);

        if (billet is null)
            throw new UnauthorizedAccessException("Billet introuvable ou accès refusé.");

        var dto = MapToDto(billet);
        var qrPng = _qrCodeService.GenererPng(dto.Reference);
        QuestPDF.Settings.License = LicenseType.Community;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A5.Landscape());
                page.Margin(20);
                page.Content().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("CineManager — Billet électronique").Bold().FontSize(16);
                        col.Item().Text($"Film : {dto.FilmTitre}");
                        col.Item().Text($"Séance : {dto.DateSeance:dd/MM/yyyy HH:mm}");
                        col.Item().Text($"Salle : {dto.SalleNom}");
                        col.Item().Text($"Référence : {dto.Reference}").Bold();
                        col.Item().Text($"Tarif : {dto.Prix:0.00} MAD");
                    });

                    row.ConstantItem(140).AlignCenter().AlignMiddle().Image(qrPng);
                });
            });
        });

        return document.GeneratePdf();
    }

    private IQueryable<Billet> LoadBilletQuery() =>
        _context.Billets
            .AsNoTracking()
            .Include(b => b.Reservation)
                .ThenInclude(r => r.Seance)
                    .ThenInclude(s => s.Film)
            .Include(b => b.Reservation)
                .ThenInclude(r => r.Seance)
                    .ThenInclude(s => s.Salle);

    private TicketDto MapToDto(Billet billet)
    {
        var seance = billet.Reservation.Seance;

        // Remplace DateDebutSeance par la vraie propriété DateTime de Seance (ex. DateSeance, Debut, HeureDebut)
        var dateSeance = seance.DateHeureDebut; 


        return new TicketDto
        {
            BilletId = billet.Id,
            ReservationId = billet.ReservationId,
            Reference = billet.Reference,
            FilmTitre = seance.Film.Titre,
            DateSeance = dateSeance,
            SalleNom = seance.Salle.Nom,
            Prix = 0m, // Remplace par la propriété tarifaire réelle si disponible (ex. seance.Tarif)
            QrDataUri = _qrCodeService.GenererDataUri(billet.Reference)
        };
    }
}
