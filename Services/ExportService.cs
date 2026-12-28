using ClosedXML.Excel;
using CineManager.Data;
using CineManager.Models.DTOs;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CineManager.Services;

public class ExportService : IExportService
{
    private readonly ApplicationDbContext _db;
    private readonly IDashboardService _dashboardService;

    public ExportService(ApplicationDbContext db, IDashboardService dashboardService)
    {
        _db = db;
        _dashboardService = dashboardService;
    }

    public async Task<byte[]> ExporterDashboardPdfAsync(DateTime debut, DateTime fin)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var resume = await _dashboardService.GetResumeAsync(debut, fin);
        var occupation = await _dashboardService.GetTauxOccupationParSalleAsync(debut, fin);
        var topFilms = await _dashboardService.GetFilmsLesPlusVusAsync(10, debut, fin);

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Text($"CineManager — Rapport Dashboard ({debut:yyyy-MM-dd} au {fin:yyyy-MM-dd})")
                    .SemiBold().FontSize(15);

                page.Content().Column(col =>
                {
                    col.Spacing(12);

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"Réservations payées : {resume.NombreReservationsPayees}");
                        row.RelativeItem().Text($"Places vendues : {resume.PlacesVendues}");
                        row.RelativeItem().Text($"Recettes : {resume.RecettesTotales:N2} MAD");
                        row.RelativeItem().Text($"Occupation moy. : {resume.TauxOccupationMoyen:N1} %");
                    });

                    col.Item().Text("Occupation par salle").Bold().FontSize(12);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(3);
                            c.RelativeColumn(1);
                            c.RelativeColumn(1);
                            c.RelativeColumn(1);
                        });
                        table.Header(h =>
                        {
                            h.Cell().Text("Salle").Bold();
                            h.Cell().Text("Capacité").Bold();
                            h.Cell().Text("Places").Bold();
                            h.Cell().Text("Taux (%)").Bold();
                        });
                        foreach (var s in occupation)
                        {
                            table.Cell().Text(s.NomSalle);
                            table.Cell().Text(s.CapaciteTotale.ToString());
                            table.Cell().Text(s.PlacesVendues.ToString());
                            table.Cell().Text($"{s.TauxOccupation:N1}");
                        }
                    });

                    col.Item().Text("Top films").Bold().FontSize(12);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(4);
                            c.RelativeColumn(1);
                            c.RelativeColumn(2);
                        });
                        table.Header(h =>
                        {
                            h.Cell().Text("Film").Bold();
                            h.Cell().Text("Places").Bold();
                            h.Cell().Text("Recettes (MAD)").Bold();
                        });
                        foreach (var f in topFilms)
                        {
                            table.Cell().Text(f.Titre);
                            table.Cell().Text(f.PlacesVendues.ToString());
                            table.Cell().Text($"{f.Recettes:N2}");
                        }
                    });
                });

                page.Footer().AlignRight().Text(x =>
                {
                    x.Span("Généré le ");
                    x.Span(DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                });
            });
        });

        return doc.GeneratePdf();
    }

    public async Task<byte[]> ExporterDashboardExcelAsync(DateTime debut, DateTime fin)
    {
        var resume = await _dashboardService.GetResumeAsync(debut, fin);
        var occupation = await _dashboardService.GetTauxOccupationParSalleAsync(debut, fin);
        var topFilms = await _dashboardService.GetFilmsLesPlusVusAsync(10, debut, fin);

        using var wb = new XLWorkbook();

        var wsKpi = wb.Worksheets.Add("Resume");
        wsKpi.Cell(1, 1).Value = "Indicateur";
        wsKpi.Cell(1, 2).Value = "Valeur";
        wsKpi.Cell(2, 1).Value = "Réservations payées";
        wsKpi.Cell(2, 2).Value = resume.NombreReservationsPayees;
        wsKpi.Cell(3, 1).Value = "Places vendues";
        wsKpi.Cell(3, 2).Value = resume.PlacesVendues;
        wsKpi.Cell(4, 1).Value = "Recettes (MAD)";
        wsKpi.Cell(4, 2).Value = resume.RecettesTotales;
        wsKpi.Cell(5, 1).Value = "Occupation moyenne (%)";
        wsKpi.Cell(5, 2).Value = resume.TauxOccupationMoyen;
        wsKpi.Columns().AdjustToContents();

        var wsSalles = wb.Worksheets.Add("OccupationSalles");
        wsSalles.Cell(1, 1).Value = "Salle";
        wsSalles.Cell(1, 2).Value = "Capacité";
        wsSalles.Cell(1, 3).Value = "Places vendues";
        wsSalles.Cell(1, 4).Value = "Taux (%)";
        for (int i = 0; i < occupation.Count; i++)
        {
            var r = i + 2;
            wsSalles.Cell(r, 1).Value = occupation[i].NomSalle;
            wsSalles.Cell(r, 2).Value = occupation[i].CapaciteTotale;
            wsSalles.Cell(r, 3).Value = occupation[i].PlacesVendues;
            wsSalles.Cell(r, 4).Value = occupation[i].TauxOccupation;
        }
        wsSalles.Columns().AdjustToContents();

        var wsFilms = wb.Worksheets.Add("TopFilms");
        wsFilms.Cell(1, 1).Value = "Film";
        wsFilms.Cell(1, 2).Value = "Places vendues";
        wsFilms.Cell(1, 3).Value = "Recettes (MAD)";
        for (int i = 0; i < topFilms.Count; i++)
        {
            var r = i + 2;
            wsFilms.Cell(r, 1).Value = topFilms[i].Titre;
            wsFilms.Cell(r, 2).Value = topFilms[i].PlacesVendues;
            wsFilms.Cell(r, 3).Value = topFilms[i].Recettes;
        }
        wsFilms.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> ExporterReservationsExcelAsync(DateTime debut, DateTime fin)
    {
        var rows = await _db.Reservations
            .AsNoTracking()
            .Where(r => r.Statut == StatutReservation.Payee
                     && r.Seance.DateHeureDebut >= debut
                     && r.Seance.DateHeureDebut <= fin)
            .OrderByDescending(r => r.Seance.DateHeureDebut)
            .Select(r => new
            {
                r.Id,
                DateSeance = r.Seance.DateHeureDebut,
                Film = r.Seance.Film.Titre,
                Salle = r.Seance.Salle.Nom,
                Places = 1, // À remplacer par le vrai compteur/collection (ex. r.Billets.Count ou r.NombrePlaces)
                Montant = r.MontantTotal
            })
            .ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("ReservationsPayees");
        ws.Cell(1, 1).Value = "Id";
        ws.Cell(1, 2).Value = "Date séance";
        ws.Cell(1, 3).Value = "Film";
        ws.Cell(1, 4).Value = "Salle";
        ws.Cell(1, 5).Value = "Places";
        ws.Cell(1, 6).Value = "Montant (MAD)";

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var r = i + 2;
            ws.Cell(r, 1).Value = row.Id;
            ws.Cell(r, 2).Value = row.DateSeance;
            ws.Cell(r, 3).Value = row.Film;
            ws.Cell(r, 4).Value = row.Salle;
            ws.Cell(r, 5).Value = row.Places;
            ws.Cell(r, 6).Value = row.Montant;
        }

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
