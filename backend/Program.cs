// This file is the backend composition root: it configures options, persistence, HTTP clients, centralized ProblemDetails handling, CORS, database startup, and endpoint groups.
using AiAvatar.Backend.Data;
using AiAvatar.Backend.Endpoints;
using AiAvatar.Backend.Infrastructure;
using AiAvatar.Backend.Options;
using AiAvatar.Backend.Services;
using AiAvatar.Backend.Services.Concurrency;
using AiAvatar.Backend.Services.Ollama;
using AiAvatar.Backend.Services.Persistence;
using AiAvatar.Backend.Services.Speech;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://localhost:5191");

builder.Services
    .AddOptions<OllamaOptions>()
    .Bind(builder.Configuration.GetSection(OllamaOptions.SectionName))
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.Model),
        "Ollama:Model must be configured in backend/appsettings.json or an explicit ASP.NET Core configuration override.")
    .Validate(
        options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _),
        "Ollama:BaseUrl must be an absolute URI.")
    .Validate(
        options => options.ContextLength > 0,
        "Ollama:ContextLength must be greater than zero.")
    .Validate(
        options => options.NumGpu >= -1,
        "Ollama:NumGpu must be -1 or greater. Use 0 for CPU inference or -1 for automatic GPU selection.")
    .Validate(
        options => options.MaxOutputTokens > 0 && options.MaxOutputTokens < options.ContextLength,
        "Ollama:MaxOutputTokens must be greater than zero and smaller than ContextLength.")
    .Validate(
        options => options.ContextSafetyReserveTokens > 0 &&
                   options.MaxOutputTokens + options.ContextSafetyReserveTokens < options.ContextLength,
        "Ollama:ContextSafetyReserveTokens must leave room inside ContextLength after the output reserve.")
    .ValidateOnStart();
builder.Services.Configure<CharacterOptions>(
    builder.Configuration.GetSection(CharacterOptions.SectionName));
builder.Services
    .AddOptions<KokoroOptions>()
    .Bind(builder.Configuration.GetSection(KokoroOptions.SectionName))
    .Validate(options =>
        options.MaxTextCharacters > 0 && options.SynthesisTimeoutSeconds > 0 &&
        !string.IsNullOrWhiteSpace(options.ChineseModelPath) &&
        !string.IsNullOrWhiteSpace(options.EnglishModelPath) &&
        !string.IsNullOrWhiteSpace(options.ChineseVoice) &&
        !string.IsNullOrWhiteSpace(options.EnglishVoice),
        "Kokoro requires a model path and voice for each language, a positive text limit, and a positive synthesis timeout.")
    .ValidateOnStart();

var configuredDatabase = builder.Configuration.GetConnectionString("AvatarDatabase")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:AvatarDatabase is missing from appsettings.json.");

var sqliteConnection = new SqliteConnectionStringBuilder(configuredDatabase);
if (!Path.IsPathRooted(sqliteConnection.DataSource))
{
    sqliteConnection.DataSource = Path.GetFullPath(
        Path.Combine(builder.Environment.ContentRootPath, sqliteConnection.DataSource));
}

var databaseDirectory = Path.GetDirectoryName(sqliteConnection.DataSource);
if (!string.IsNullOrWhiteSpace(databaseDirectory))
{
    Directory.CreateDirectory(databaseDirectory);
}

sqliteConnection.ForeignKeys = true;

builder.Services.AddDbContext<AvatarDbContext>(options =>
    options.UseSqlite(sqliteConnection.ConnectionString));
builder.Services.AddScoped<IChatTurnRepository, ChatTurnRepository>();
builder.Services.AddScoped<IConversationHistoryReader, ConversationHistoryReader>();
builder.Services.AddScoped<ConversationArchiveReader>();
builder.Services.AddSingleton<ConversationContextPolicy>();
builder.Services.AddScoped<ISpeechRepository, SpeechRepository>();
builder.Services.AddScoped<ChatTurnService>();
builder.Services.AddSingleton<ConversationTurnGate>();
builder.Services.AddScoped<SpeechSynthesisService>();
builder.Services.AddSingleton<ISpeechSynthesizer, KokoroSpeechSynthesizer>();
builder.Services.AddSingleton<TtsTelemetryQueue>();
builder.Services.AddSingleton<ITtsTelemetrySink>(serviceProvider =>
    serviceProvider.GetRequiredService<TtsTelemetryQueue>());
builder.Services.AddHostedService<TtsTelemetryBackgroundService>();

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddSingleton<OllamaRequestFactory>();
builder.Services.AddSingleton<OllamaResponseParser>();
builder.Services.AddHttpClient<OllamaClient>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(120);
});
builder.Services.AddTransient<IChatDecisionGenerator>(serviceProvider =>
    serviceProvider.GetRequiredService<OllamaClient>());

builder.Services.AddCors(options =>
{
    options.AddPolicy("NextJsDevelopment", policy =>
    {
        policy
            .WithOrigins("http://localhost:3000", "http://127.0.0.1:3000")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// Force construction at startup so an impossible context budget (for example, a system
// prompt that leaves no room for any user message) fails fast as a configuration error.
_ = app.Services.GetRequiredService<ConversationContextPolicy>();

await using (var scope = app.Services.CreateAsyncScope())
{
    var database = scope.ServiceProvider.GetRequiredService<AvatarDbContext>();
    await database.Database.MigrateAsync();
    await database.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
}

app.UseExceptionHandler();
app.UseCors("NextJsDevelopment");
app.MapHealthEndpoints();
app.MapChatEndpoints();
app.MapSpeechEndpoints();

app.Run();
