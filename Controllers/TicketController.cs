using System.Security.Claims;
using CineManager.Data;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Controllers;

[Authorize]
public class TicketController : Controller
{
    private readonly ITicketService _ticketService;
    private readonly ApplicationDbContext _db;

    public TicketController(ITicketService ticketService, ApplicationDbContext db)
    {
        _ticketService = ticketService;
        _db = db;
    }

    private bool IsStaff => User.IsInRole("Administrateur") || User.IsInRole("Caissier");

    public async Task<IActionResult> Show(int reservationId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Challenge();

        var ownerId = userId;
        if (IsStaff)
        {
            var res = await _db.Reservations.AsNoTracking().FirstOrDefaultAsync(r => r.Id == reservationId);
            if (res is null) return NotFound();
            ownerId = res.UserId ?? userId;
        }

        var tickets = await _ticketService.GetParReservationAsync(reservationId, ownerId);
        if (tickets.Count == 0 && !IsStaff) return NotFound();

        return View(tickets);
    }

    [HttpGet]
    public async Task<IActionResult> Pdf(int reservationId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Challenge();

        var billet = await _db.Billets
            .AsNoTracking()
            .Include(b => b.Reservation)
            .FirstOrDefaultAsync(b => b.ReservationId == reservationId);

        if (billet is null) return NotFound();
        if (!IsStaff && billet.Reservation.UserId != userId)
            return Forbid();

        var ownerId = billet.Reservation.UserId ?? userId;
        var pdfBytes = await _ticketService.TelechargerPdfAsync(billet.Id, ownerId);
        return File(pdfBytes, "application/pdf", $"billet-reservation-{reservationId}.pdf");
    }

    public async Task<IActionResult> DownloadPdf(int billetId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Challenge();

        var billet = await _db.Billets
            .AsNoTracking()
            .Include(b => b.Reservation)
            .FirstOrDefaultAsync(b => b.Id == billetId);

        if (billet is null) return NotFound();
        if (!IsStaff && billet.Reservation.UserId != userId)
            return StatusCode(StatusCodes.Status403Forbidden, "Vous n'êtes pas autorisé à télécharger ce billet.");

        try
        {
            var ownerId = billet.Reservation.UserId ?? userId;
            var pdfBytes = await _ticketService.TelechargerPdfAsync(billetId, ownerId);
            return File(pdfBytes, "application/pdf", $"billet-{billetId}.pdf");
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Vous n'êtes pas autorisé à télécharger ce billet.");
        }
    }
}
