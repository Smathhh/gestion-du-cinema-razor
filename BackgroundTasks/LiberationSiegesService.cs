using CineManager.Data;
using Microsoft.EntityFrameworkCore;
namespace CineManager.BackgroundTasks;
public class LiberationSiegesService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LiberationSiegesService> _logger;
    public LiberationSiegesService(IServiceScopeFactory scopeFactory, ILogger<LiberationSiegesService> logger)
    { _scopeFactory = scopeFactory; _logger = logger; }
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope(); // DbContext est Scoped
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var n = await db.SiegesVerrous
                .Where(v => v.ExpireLe < DateTime.UtcNow)
                .ExecuteDeleteAsync(ct);
                if (n > 0) _logger.LogInformation("{N} verrous de sièges expirés libérés", n);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Erreur libération des sièges");
            }
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
        }
    }
}