namespace CineManager.Services.Interface;

public record AiAssistantReply(string Answer, string Source);

public interface IAiAssistantService
{
    Task<AiAssistantReply> AskAsync(string question, CancellationToken ct = default);
}
