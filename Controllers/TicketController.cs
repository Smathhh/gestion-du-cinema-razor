using System.Security.Claims;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineManager.Controllers;

[Authorize]
public class TicketController : Controller
{
    private readonly ITicketService _ticketService;

    public TicketController(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }

    public async Task<IActionResult> Show(int reservationId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Challenge();

        var tickets = await _ticketService.GetParReservationAsync(reservationId, userId);
        if (tickets.Count == 0) return NotFound();

        return View(tickets);
    }

    public async Task<IActionResult> DownloadPdf(int billetId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Challenge();

        try
        {
            var pdfBytes = await _ticketService.TelechargerPdfAsync(billetId, userId);
            return File(pdfBytes, "application/pdf", $"billet-{billetId}.pdf");
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden, "Vous n'êtes pas autorisé à télécharger ce billet.");
        }
    }
}
