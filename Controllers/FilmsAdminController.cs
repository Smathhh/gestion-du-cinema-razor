using CineManager.Models.DTOs;
using CineManager.Models.Entities;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineManager.Controllers
{
    [Authorize(Roles = "Administrateur")]
    [Route("Admin/Films")]
    public class FilmsAdminController : Controller
    {
        private readonly IFilmService _filmService;
        private readonly ISynopsisGeneratorService _synopsisService;

        public FilmsAdminController(IFilmService filmService, ISynopsisGeneratorService synopsisService)
        {
            _filmService = filmService;
            _synopsisService = synopsisService;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(string? recherche, int page = 1)
        {
            var result = await _filmService.GetAllAsync(recherche, page, 10);
            ViewBag.Recherche = recherche;
            return View(result);
        }

        [HttpGet("Create")]
        public IActionResult Create()
        {
            return View(new Film { ClassificationAge = "Tout public", EstALAffiche = true });
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Film film, IFormFile? affiche)
        {
            ModelState.Remove(nameof(Film.Seances));
            if (!ModelState.IsValid)
                return View(film);

            try
            {
                await _filmService.CreateAsync(film, affiche);
                TempData["Success"] = "Film ajouté avec succès.";
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("affiche", ex.Message);
                return View(film);
            }
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var film = await _filmService.GetByIdAsync(id);
            if (film == null) return NotFound();
            return View(film);
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Film film, IFormFile? nouvelleAffiche)
        {
            if (id != film.Id) return BadRequest();
            ModelState.Remove(nameof(Film.Seances));
            if (!ModelState.IsValid) return View(film);

            try
            {
                await _filmService.UpdateAsync(film, nouvelleAffiche);
                TempData["Success"] = "Film mis à jour avec succès.";
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("nouvelleAffiche", ex.Message);
                return View(film);
            }
        }

        [HttpPost("GenererSynopsis")]
        public async Task<IActionResult> GenererSynopsis([FromBody] SynopsisRequestDto req, CancellationToken ct)
        {
            var texte = string.IsNullOrWhiteSpace(req.SynopsisExistant)
                ? await _synopsisService.GenererAsync(req.Titre, req.Genre ?? "Drame", ct)
                : await _synopsisService.ReformulerAsync(req.SynopsisExistant, ct);

            return Ok(new { synopsis = texte });
        }

        [HttpPost("Delete/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _filmService.DeleteAsync(id);
                TempData["Success"] = "Film supprimé.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
