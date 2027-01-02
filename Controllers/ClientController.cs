using System.Security.Cryptography;
using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Models.ViewModels;
using CineManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Controllers;

[Authorize]
public class ClientController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;

    public ClientController(UserManager<ApplicationUser> users, ApplicationDbContext db, IAuditService audit)
    {
        _users = users;
        _db = db;
        _audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var carte = await _db.CartesFidelite.FirstOrDefaultAsync(c => c.UserId == user.Id);
        var now = DateTime.Now;

        var favoris = await _db.Favoris
            .AsNoTracking()
            .Include(f => f.Film)
            .Where(f => f.UserId == user.Id)
            .Select(f => new FavoriVm
            {
                FilmId = f.FilmId,
                Titre = f.Film.Titre,
                Genre = f.Film.Genre,
                AfficheUrl = f.Film.AfficheUrl,
                NbSeancesAVenir = _db.Seances.Count(s =>
                    s.FilmId == f.FilmId && !s.EstAnnulee && s.DateHeureDebut >= now)
            })
            .ToListAsync();

        var bons = await _db.BonsCadeaux
            .AsNoTracking()
            .Where(b => b.AcheteurId == user.Id)
            .OrderByDescending(b => b.Id)
            .ToListAsync();

        var vm = new ProfileVm
        {
            NomComplet = user.NomComplet,
            Email = user.Email ?? "",
            DateInscription = user.DateInscription,
            CarteFidelite = carte,
            Favoris = favoris,
            BonsCadeaux = bons
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(ProfileVm vm)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        user.NomComplet = vm.NomComplet.Trim();
        var updateRes = await _users.UpdateAsync(user);
        if (!updateRes.Succeeded)
        {
            TempData["ProfileError"] = string.Join(" ", updateRes.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Profile));
        }

        if (!string.IsNullOrWhiteSpace(vm.CurrentPassword) && !string.IsNullOrWhiteSpace(vm.NewPassword))
        {
            if (vm.NewPassword != vm.ConfirmNewPassword)
            {
                TempData["ProfileError"] = "Les nouveaux mots de passe ne correspondent pas.";
                return RedirectToAction(nameof(Profile));
            }

            var pwdRes = await _users.ChangePasswordAsync(user, vm.CurrentPassword, vm.NewPassword);
            if (!pwdRes.Succeeded)
            {
                TempData["ProfileError"] = string.Join(" ", pwdRes.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Profile));
            }
            await _audit.LogAsync("ChangementMotDePasse", $"Utilisateur {user.Email}", user.Id);
        }

        await _audit.LogAsync("MiseAJourProfil", $"Profil mis à jour : {user.Email}", user.Id);
        TempData["ProfileSuccess"] = "Votre profil a été mis à jour avec succès.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActiverFidelite()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        if (!await _db.CartesFidelite.AnyAsync(c => c.UserId == user.Id))
        {
            _db.CartesFidelite.Add(new CarteFidelite
            {
                UserId = user.Id,
                Points = 10,
                Niveau = NiveauFidelite.Bronze,
                DateCreation = DateTime.UtcNow,
                DateDernierGain = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            await _audit.LogAsync("ActivationFidelite", $"Carte fidélité activée : {user.Email}", user.Id);
            TempData["ProfileSuccess"] = "Votre carte de fidélité est activée (+10 points de bienvenue) !";
        }

        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EchangerPoints()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var carte = await _db.CartesFidelite.FirstOrDefaultAsync(c => c.UserId == user.Id);
        if (carte is null || carte.Points < 50)
        {
            TempData["ProfileError"] = "Vous devez disposer d'au moins 50 points pour obtenir une place offerte.";
            return RedirectToAction(nameof(Profile));
        }

        carte.Points -= 50;
        var code = $"FID-{RandomNumberGenerator.GetHexString(6)}";
        _db.BonsCadeaux.Add(new BonCadeau
        {
            Code = code,
            Montant = 70m,
            EstUtilise = false,
            AcheteurId = user.Id,
            DateExpiration = DateTime.UtcNow.AddMonths(12)
        });

        await _db.SaveChangesAsync();
        await _audit.LogAsync("EchangePointsFidelite", $"50 pts -> Bon {code} (70 MAD)", user.Id);

        TempData["ProfileSuccess"] = $"50 points échangés ! Votre bon place offerte : {code} (valeur 70,00 MAD).";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcheterBonCadeau(decimal montant)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        if (montant is not (50m or 100m or 200m))
        {
            TempData["ProfileError"] = "Montant de bon cadeau invalide.";
            return RedirectToAction(nameof(Profile));
        }

        var code = $"GC-{RandomNumberGenerator.GetHexString(6)}";
        _db.BonsCadeaux.Add(new BonCadeau
        {
            Code = code,
            Montant = montant,
            EstUtilise = false,
            AcheteurId = user.Id,
            DateExpiration = DateTime.UtcNow.AddMonths(12)
        });

        await _db.SaveChangesAsync();
        await _audit.LogAsync("AchatBonCadeau", $"Bon {code} ({montant:0.00} MAD)", user.Id);

        TempData["ProfileSuccess"] = $"Bon cadeau créé avec succès ! Code : {code} ({montant:0.00} MAD).";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFavori(int filmId, string? returnUrl = null)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var existing = await _db.Favoris.FirstOrDefaultAsync(f => f.UserId == user.Id && f.FilmId == filmId);
        if (existing is not null)
        {
            _db.Favoris.Remove(existing);
            TempData["FavoriMessage"] = "Film retiré de vos favoris.";
        }
        else
        {
            _db.Favoris.Add(new Favori { UserId = user.Id, FilmId = filmId });
            TempData["FavoriMessage"] = "Film ajouté à vos favoris ! Vous serez alerté des nouvelles séances.";
        }

        await _db.SaveChangesAsync();

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Details", "Films", new { id = filmId });
    }
}
