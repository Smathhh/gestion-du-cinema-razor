using Microsoft.Extensions.Logging;

namespace CineManager.Services;

public class NullEmailService : IEmailService
{
    private readonly ILogger<NullEmailService> _logger;

    public NullEmailService(ILogger<NullEmailService> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(string to, string subject, string htmlBody)
    {
        _logger.LogInformation("Email simulé -> {To} | {Subject}", to, subject);
        return Task.CompletedTask;
    }
}
