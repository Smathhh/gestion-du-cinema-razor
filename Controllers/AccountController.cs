using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Models.ViewModels;
using CineManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CineManager.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;
    private readonly IWebHostEnvironment _env;

    public AccountController(
        UserManager<ApplicationUser> users,
        SignInManager<ApplicationUser> signIn,
        ApplicationDbContext db,
        IAuditService audit,
        IWebHostEnvironment env)
    {
        _users = users;
        _signIn = signIn;
        _db = db;
        _audit = audit;
        _env = env;
    }

    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterVm vm, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(vm);

        var user = new ApplicationUser
        {
            UserName = vm.Email,
            Email = vm.Email,
            NomComplet = vm.NomComplet
        };

        var result = await _users.CreateAsync(user, vm.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError("", e.Description);
            return View(vm);
        }

        await _users.AddToRoleAsync(user, "Client");

        // Création automatique de la carte de fidélité (BF23 : niveau Bronze, 10 pts de bienvenue)
        _db.CartesFidelite.Add(new CarteFidelite
        {
            UserId = user.Id,
            Points = 10,
            Niveau = NiveauFidelite.Bronze,
            DateCreation = DateTime.UtcNow,
            DateDernierGain = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        await _audit.LogAsync("Inscription", $"Nouveau client {vm.Email}", user.Id);
        await _signIn.SignInAsync(user, isPersistent: false);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginVm vm, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(vm);

        var result = await _signIn.PasswordSignInAsync(
            vm.Email, vm.Password, vm.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            await _audit.LogAsync("Connexion", $"Connexion réussie : {vm.Email}");
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            var user = await _users.FindByEmailAsync(vm.Email);
            if (user is not null && await _users.IsInRoleAsync(user, "Administrateur"))
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            if (user is not null && await _users.IsInRoleAsync(user, "Caissier"))
                return RedirectToAction("Index", "Guichet", new { area = "Caisse" });

            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            await _audit.LogAsync("CompteBloque", $"Compte bloqué : {vm.Email}");
            ModelState.AddModelError("", "Compte bloqué 15 minutes (trop de tentatives).");
        }
        else
        {
            await _audit.LogAsync("ConnexionEchec", $"Échec : {vm.Email}");
            ModelState.AddModelError("", "Email ou mot de passe incorrect.");
        }

        return View(vm);
    }

    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordVm());

    [HttpPost]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _users.FindByEmailAsync(vm.Email);
        if (user is not null)
        {
            var token = await _users.GeneratePasswordResetTokenAsync(user);
            await _audit.LogAsync("DemandeResetMdp", $"Demande de réinitialisation : {vm.Email}", user.Id);

            if (_env.IsDevelopment())
            {
                var resetUrl = Url.Action(nameof(ResetPassword), "Account",
                    new { email = vm.Email, token }, Request.Scheme);
                TempData["ResetLink"] = resetUrl;
            }
        }

        TempData["ForgotSuccess"] = "Si un compte existe pour cette adresse, un lien de réinitialisation a été généré.";
        return RedirectToAction(nameof(ForgotPassword));
    }

    [HttpGet]
    public IActionResult ResetPassword(string? email, string? token)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            return RedirectToAction(nameof(Login));

        return View(new ResetPasswordVm { Email = email, Token = token });
    }

    [HttpPost]
    public async Task<IActionResult> ResetPassword(ResetPasswordVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _users.FindByEmailAsync(vm.Email);
        if (user is null)
        {
            TempData["ResetSuccess"] = "Mot de passe réinitialisé. Vous pouvez maintenant vous connecter.";
            return RedirectToAction(nameof(Login));
        }

        var res = await _users.ResetPasswordAsync(user, vm.Token, vm.Password);
        if (!res.Succeeded)
        {
            foreach (var e in res.Errors)
                ModelState.AddModelError("", e.Description);
            return View(vm);
        }

        await _audit.LogAsync("ResetMdp", $"Mot de passe réinitialisé : {vm.Email}", user.Id);
        TempData["ResetSuccess"] = "Votre mot de passe a été modifié avec succès. Connectez-vous.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> Logout()
    {
        await _audit.LogAsync("Deconnexion", "Déconnexion");
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();
}
