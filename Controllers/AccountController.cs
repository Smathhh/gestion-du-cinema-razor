using System.Net;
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
    private readonly IEmailService _email;
    private readonly IConfiguration _cfg;

    public AccountController(
        UserManager<ApplicationUser> users,
        SignInManager<ApplicationUser> signIn,
        ApplicationDbContext db,
        IAuditService audit,
        IWebHostEnvironment env,
        IEmailService email,
        IConfiguration cfg)
    {
        _users = users;
        _signIn = signIn;
        _db = db;
        _audit = audit;
        _env = env;
        _email = email;
        _cfg = cfg;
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

        var confirmUrl = await SendConfirmationEmailAsync(user, returnUrl);
        TempData["ConfirmEmailAddress"] = user.Email;
        TempData["ConfirmReturnUrl"] = returnUrl;
        if (string.IsNullOrWhiteSpace(_cfg["Smtp:Host"]))
            TempData["FallbackConfirmUrl"] = confirmUrl;

        return RedirectToAction(nameof(RegisterConfirmation), new { email = user.Email, returnUrl });
    }

    [HttpGet]
    public IActionResult RegisterConfirmation(string? email = null, string? returnUrl = null)
    {
        ViewData["Email"] = email ?? TempData["ConfirmEmailAddress"]?.ToString();
        ViewData["ReturnUrl"] = returnUrl ?? TempData["ConfirmReturnUrl"]?.ToString();
        ViewData["SmtpConfigured"] = !string.IsNullOrWhiteSpace(_cfg["Smtp:Host"]);
        ViewData["FallbackConfirmUrl"] = TempData["FallbackConfirmUrl"]?.ToString();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> ResendConfirmationEmail(string email, string? returnUrl = null)
    {
        if (!string.IsNullOrWhiteSpace(email))
        {
            var user = await _users.FindByEmailAsync(email);
            if (user is not null && !user.EmailConfirmed)
            {
                var confirmUrl = await SendConfirmationEmailAsync(user, returnUrl);
                if (string.IsNullOrWhiteSpace(_cfg["Smtp:Host"]))
                    TempData["FallbackConfirmUrl"] = confirmUrl;
            }
        }

        TempData["ResendSuccess"] = "Un nouvel email de confirmation a été envoyé si ce compte existe et n'est pas encore confirmé.";
        return RedirectToAction(nameof(RegisterConfirmation), new { email, returnUrl });
    }

    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(string? userId, string? token, string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            return View("ConfirmEmail", false);

        var user = await _users.FindByIdAsync(userId);
        if (user is null)
            return View("ConfirmEmail", false);

        var res = await _users.ConfirmEmailAsync(user, token);
        if (!res.Succeeded)
            return View("ConfirmEmail", false);

        await _audit.LogAsync("ConfirmationEmail", $"Email confirmé : {user.Email}", user.Id);
        await _signIn.SignInAsync(user, isPersistent: false);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return View("ConfirmEmail", true);
    }

    private async Task<string> SendConfirmationEmailAsync(ApplicationUser user, string? returnUrl)
    {
        var token = await _users.GenerateEmailConfirmationTokenAsync(user);
        var confirmUrl = Url.Action(
            nameof(ConfirmEmail),
            "Account",
            new { userId = user.Id, token, returnUrl },
            Request.Scheme)!;

        var safeName = WebUtility.HtmlEncode(user.NomComplet);
        var safeUrl = WebUtility.HtmlEncode(confirmUrl);
        var html = $@"
<div style=""font-family:Arial,sans-serif;max-width:560px;margin:0 auto;padding:24px;background:#f8fafc;border-radius:12px;border:1px solid #e2e8f0;"">
  <div style=""background:#0b1120;color:#ffffff;padding:18px 24px;border-radius:8px;margin-bottom:20px;"">
    <h2 style=""margin:0;font-size:20px;"">Cine<span style=""color:#22d3ee;"">Manager</span></h2>
  </div>
  <h3 style=""color:#0f172a;margin-top:0;"">Bienvenue, {safeName} !</h3>
  <p style=""color:#334155;line-height:1.6;"">Merci d'avoir créé votre compte CineManager. Votre carte de fidélité Bronze est prête avec <strong>10 points de bienvenue</strong>.</p>
  <p style=""color:#334155;line-height:1.6;"">Cliquez sur le bouton ci-dessous pour confirmer votre adresse email et activer votre compte :</p>
  <p style=""text-align:center;margin:28px 0;"">
    <a href=""{safeUrl}"" style=""display:inline-block;padding:12px 28px;background:#4f46e5;color:#ffffff;text-decoration:none;border-radius:8px;font-weight:bold;"">Confirmer mon compte</a>
  </p>
  <p style=""color:#64748b;font-size:12px;word-break:break-all;"">Si le bouton ne fonctionne pas, copiez ce lien dans votre navigateur :<br/>{safeUrl}</p>
</div>";

        await _email.SendAsync(user.Email!, "Confirmez votre compte CineManager", html);
        return confirmUrl;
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

        var existingUser = await _users.FindByEmailAsync(vm.Email);
        if (existingUser is not null && !existingUser.EmailConfirmed
            && await _users.CheckPasswordAsync(existingUser, vm.Password))
        {
            ModelState.AddModelError("", "Votre adresse email n'est pas encore confirmée. Vérifiez votre boîte de réception.");
            ViewData["UnconfirmedEmail"] = vm.Email;
            return View(vm);
        }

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
