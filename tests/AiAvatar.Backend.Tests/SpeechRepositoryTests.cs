using AiAvatar.Backend.Data;
using AiAvatar.Backend.Data.Entities;
using AiAvatar.Backend.Models;
using AiAvatar.Backend.Services.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AiAvatar.Backend.Tests;

public sealed class SpeechRepositoryTests
{
    [Fact]
    public async Task ProviderMigration_KeepsLegacyCosyVoiceTelemetryAndSupportsRollback()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(cancellationToken);
        await using var db = new AvatarDbContext(new DbContextOptionsBuilder<AvatarDbContext>()
            .UseSqlite(connection).Options);
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261008124233_AddTurnId", cancellationToken);

        var conversation = new ConversationEntity { Title = "legacy telemetry" };
        var message = PersistenceTestFixture.Message(
            conversation.Id, Guid.NewGuid(), "assistant", "Hello", DateTime.UtcNow);
        db.AddRange(conversation, message);
        await db.SaveChangesAsync(cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "TtsTelemetry" ("Id", "MessageId", "Model", "SynthesisDurationMs", "UsedFp16", "CreatedAtUtc")
            VALUES ({Guid.NewGuid()}, {message.Id}, {"legacy-cosy"}, {500}, {true}, {DateTime.UtcNow})
            """, cancellationToken);

        await migrator.MigrateAsync(cancellationToken: cancellationToken);
        var legacy = await db.TtsTelemetry.AsNoTracking().SingleAsync(cancellationToken);
        Assert.Equal("CosyVoice", legacy.Provider);
        Assert.Equal(500, legacy.SynthesisDurationMs);
        Assert.Null(legacy.RealTimeFactor);

        var repository = new SpeechRepository(db);
        await repository.SaveTtsTelemetryAsync(message.Id,
            new TtsTelemetryRecord(250, "kokoro", "af_heart", 2000, 0.125),
            cancellationToken);
        var snapshots = await db.TtsTelemetry.AsNoTracking().ToListAsync(cancellationToken);
        Assert.Equal(2, snapshots.Count);
        Assert.Contains(snapshots, item => item.Id == legacy.Id && item.Provider == "CosyVoice");
        Assert.Contains(snapshots, item => item.Provider == "Kokoro" && item.RealTimeFactor == 0.125);
        await migrator.MigrateAsync("20261008124233_AddTurnId", cancellationToken);
        await migrator.MigrateAsync(cancellationToken: cancellationToken);

        var retained = await db.TtsTelemetry.AsNoTracking().SingleAsync(cancellationToken);
        Assert.Equal(legacy.Id, retained.Id);
        Assert.Equal("CosyVoice", retained.Provider);
    }

    [Fact]
    public async Task GetAssistantSpeechSourceAsync_ReturnsPersistedContentLanguageAndEmotion()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var fixture = await PersistenceTestFixture.CreateAsync(cancellationToken);
        var conversation = new ConversationEntity { Title = "speech authority" };
        fixture.Db.Conversations.Add(conversation);

        var assistant = new MessageEntity
        {
            ConversationId = conversation.Id,
            TurnId = Guid.NewGuid(),
            Role = "assistant",
            Content = "persisted authoritative speech",
            Language = "en",
            Emotion = "sad",
            EmotionIntensity = 0.75,
        };
        fixture.Db.Messages.Add(assistant);
        await fixture.Db.SaveChangesAsync(cancellationToken);

        var repository = new SpeechRepository(fixture.Db);
        var source = await repository.GetAssistantSpeechSourceAsync(
            assistant.Id,
            cancellationToken);

        Assert.NotNull(source);
        Assert.Equal("persisted authoritative speech", source.Text);
        Assert.Equal("en", source.Language);
        Assert.Equal("sad", source.Emotion);
        Assert.Equal(0.75, source.EmotionIntensity);
    }

    [Fact]
    public async Task SaveTtsTelemetryAsync_PersistsTelemetrySnapshotForAssistantMessage()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var fixture = await PersistenceTestFixture.CreateAsync(cancellationToken);
        var conversation = new ConversationEntity { Title = "tts telemetry" };
        fixture.Db.Conversations.Add(conversation);

        var assistant = new MessageEntity
        {
            ConversationId = conversation.Id,
            TurnId = Guid.NewGuid(),
            Role = "assistant",
            Content = "hello",
            Emotion = "neutral",
            EmotionIntensity = 0.2,
        };
        fixture.Db.Messages.Add(assistant);
        await fixture.Db.SaveChangesAsync(cancellationToken);

        var repository = new SpeechRepository(fixture.Db);
        var kokoro = new TtsTelemetryRecord(250, "kokoro-zh", "zf_001", AudioDurationMs: 2000, RealTimeFactor: 0.125);
        await repository.SaveTtsTelemetryAsync(assistant.Id, kokoro, cancellationToken);
        await repository.SaveTtsTelemetryAsync(assistant.Id,
            kokoro with { SynthesisDurationMs = 500, RealTimeFactor = 0.25 }, cancellationToken);

        var kokoroSnapshot = await fixture.Db.TtsTelemetry.AsNoTracking()
            .SingleAsync(item => item.MessageId == assistant.Id, cancellationToken);
        Assert.Equal("Kokoro", kokoroSnapshot.Provider);
        Assert.False(kokoroSnapshot.UsedCuda);
        Assert.False(kokoroSnapshot.UsedFp16);
        Assert.Equal(500, kokoroSnapshot.SynthesisDurationMs);
        Assert.Equal(2000, kokoroSnapshot.AudioDurationMs);
        Assert.Equal(0.25, kokoroSnapshot.RealTimeFactor);
    }
}
