// Reports backend status, Ollama status, and which Kokoro models are installed.
using AiAvatar.Backend.Models;
using AiAvatar.Backend.Services.Ollama;
using AiAvatar.Backend.Services.Speech;

namespace AiAvatar.Backend.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health", async (
            OllamaClient ollama,
            ISpeechSynthesizer speech,
            CancellationToken cancellationToken) =>
        {
            var ollamaStatus = await ollama.GetStatusAsync(cancellationToken);

            return Results.Ok(new
            {
                backend = "ok",
                database = "sqlite",
                ollamaReachable = ollamaStatus.Reachable,
                modelInstalled = ollamaStatus.ModelInstalled,
                ollamaMessage = ollamaStatus.Message,
                speechProvider = TtsTelemetryRecord.ProviderName,
                kokoroModelsInstalled = new
                {
                    zh = speech.IsModelInstalled("zh"),
                    en = speech.IsModelInstalled("en"),
                },
            });
        });

        return endpoints;
    }
}
