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
    private readonly IAuditService _audit;
    public AccountController(UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn, IAuditService audit)
    { _users = users; _signIn = signIn; _audit = audit; }
    [HttpGet] public IActionResult Register() => View();
    [HttpPost]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var user = new ApplicationUser { UserName = vm.Email, Email = vm.Email, NomComplet = vm.NomComplet };
        var result = await _users.CreateAsync(user, vm.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
            return View(vm);
        }
        await _users.AddToRoleAsync(user, "Client"); // rôle par défaut
        await _audit.LogAsync("Inscription", $"Nouveau client {vm.Email}", user.Id);
        await _signIn.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    { ViewData["ReturnUrl"] = returnUrl; return View(); }
    [HttpPost]
    public async Task<IActionResult> Login(LoginVm vm, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(vm);
        var result = await _signIn.PasswordSignInAsync(vm.Email, vm.Password,
        vm.RememberMe, lockoutOnFailure: true); // active le blocage après 5 échecs
        if (result.Succeeded)
        {
            await _audit.LogAsync("Connexion", $"Connexion réussie : {vm.Email}");
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) // anti open-redirect
                return Redirect(returnUrl);
            var user = await _users.FindByEmailAsync(vm.Email);
            if (await _users.IsInRoleAsync(user!, "Administrateur"))
                return RedirectToAction("Index", "Home", new { area = "Admin" });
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
    [HttpPost, Authorize]
    public async Task<IActionResult> Logout()
    {
        await _audit.LogAsync("Deconnexion", "Déconnexion");
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
    public IActionResult AccessDenied() => View();
}