using CineManager.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineManager.Controllers;

[AllowAnonymous]
public class AssistantController : Controller
{
    private readonly IAiAssistantService _assistant;

    public AssistantController(IAiAssistantService assistant)
    {
        _assistant = assistant;
    }

    public sealed record AskRequest(string Question);

    [HttpPost("/Assistant/Ask")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Ask([FromBody] AskRequest? request, CancellationToken ct)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Question))
            return BadRequest(new { answer = "Veuillez saisir une question." });

        var q = request.Question.Trim();
        if (q.Length > 400)
            q = q[..400];

        var reply = await _assistant.AskAsync(q, ct);
        return Ok(new { answer = reply.Answer, source = reply.Source });
    }
}
