using CineManager.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Area("Admin"), Authorize(Roles = "Administrateur")]
public class LogsController : Controller
{
    private readonly ApplicationDbContext _db;
    public LogsController(ApplicationDbContext db) => _db = db;
    public async Task<IActionResult> Index(string? action, int page = 1)
    {
        var q = _db.Logs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(action)) q = q.Where(l => l.Action == action);
        var logs = await q.OrderByDescending(l => l.DateUtc)
        .Skip((page - 1) * 50).Take(50).ToListAsync();
        return View(logs);
    }
}