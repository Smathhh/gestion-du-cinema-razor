using System.Security.Claims;
using CineManager.dtos;
using CineManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineManager.Areas.Caisse.Controllers;

[Area("Caisse")]
[Authorize(Roles = "Caissier,Administrateur")] // ou "Caissier,Admin" selon ton seed

public class ControleController : Controller
{
    private readonly ITicketValidationService _validationService;

    public ControleController(ITicketValidationService validationService)
    {
        _validationService = validationService;
    }

    public IActionResult Index() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Valider([FromBody] ValidationRequestDto req)
    {
        var caissierId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "controle";

        ResultatValidation res = req.BilletId.HasValue
            ? await _validationService.ValiderParIdAsync(req.BilletId.Value, caissierId)
            : await _validationService.ValiderParReferenceAsync(req.Reference ?? string.Empty, caissierId);

        return Json(res);
    }

    [HttpGet]
    public async Task<IActionResult> Rechercher(string nom)
    {
        var tickets = await _validationService.RechercherParNomAsync(nom);
        return Json(tickets);
    }
}
