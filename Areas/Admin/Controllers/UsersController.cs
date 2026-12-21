using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Area("Admin"), Authorize(Roles = "Administrateur")]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly IAuditService _audit;
    public UsersController(UserManager<ApplicationUser> users, IAuditService audit)
    { _users = users; _audit = audit; }
    public async Task<IActionResult> Index()
    {
        var liste = new List<(ApplicationUser user, IList<string> roles)>();
        foreach (var u in await _users.Users.OrderBy(u => u.Email).ToListAsync())
            liste.Add((u, await _users.GetRolesAsync(u)));
        return View(liste);
    }
    [HttpPost]
    public async Task<IActionResult> ChangerRole(string id, string role)
    {
        if (!DbSeeder.Roles.Contains(role)) return BadRequest(); // validation côté serveur
        var user = await _users.FindByIdAsync(id);
        if (user is null) return NotFound();
        // sécurité : l'admin ne peut pas se retirer son propre rôle
        if (user.Id == _users.GetUserId(User))
        {
            TempData["Erreur"] = "Vous ne pouvez pas modifier votre propre rôle.";
            return RedirectToAction(nameof(Index));
        }
        var anciens = await _users.GetRolesAsync(user);
        await _users.RemoveFromRolesAsync(user, anciens);
        await _users.AddToRoleAsync(user, role);
        await _audit.LogAsync("ChangementRole", $"{user.Email} : {string.Join(",", anciens)} -> {role}");
        return RedirectToAction(nameof(Index));
    }
}