using CineManager.Data;
using CineManager.Models.Entities;
namespace CineManager.Services;
public interface IAuditService
{
    Task LogAsync(string action, string? details = null, string? userId = null);
}
public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<AuditService> _logger;
    public AuditService(ApplicationDbContext db, IHttpContextAccessor http, ILogger<AuditService> logger)
    { _db = db; _http = http; _logger = logger; }
    public async Task LogAsync(string action, string? details = null, string? userId = null)
    {
        var ctx = _http.HttpContext;
        var log = new LogAction
        {
            Action = action,
            Details = details,
            UserId = userId ?? ctx?.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
            UserName = ctx?.User.Identity?.Name,
            AdresseIp = ctx?.Connection.RemoteIpAddress?.ToString()
        };
        _db.Logs.Add(log);
        await _db.SaveChangesAsync();
        _logger.LogInformation("AUDIT {Action} - {Details} - {User}", action, details, log.UserName);
    }
}