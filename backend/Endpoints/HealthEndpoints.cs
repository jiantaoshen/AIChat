// Reports which local chat and speech models are installed.
using AiAvatar.Backend.Models;
using AiAvatar.Backend.Services.LocalModel;
using AiAvatar.Backend.Services.Speech;

namespace AiAvatar.Backend.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health", (
            IChatDecisionGenerator model,
            ISpeechSynthesizer speech) =>
        {
            var modelStatus = model.GetModelStatus();

            return Results.Ok(new
            {
                backend = "ok",
                database = "sqlite",
                chatProvider = "LLamaSharp",
                modelReachable = true,
                modelInstalled = modelStatus.ModelInstalled,
                modelMessage = modelStatus.Message,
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
