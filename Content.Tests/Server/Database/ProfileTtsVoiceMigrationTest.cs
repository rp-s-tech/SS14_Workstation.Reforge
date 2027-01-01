using Content.Server.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NUnit.Framework;

namespace Content.Tests.Server.Database;

[TestFixture]
public sealed class ProfileTtsVoiceMigrationTest
{
    [Test]
    public void PostgresAddsNullableSpeechVoiceWithoutReplacingEmoteSounds()
    {
        // Generate the upgrade script offline. No PostgreSQL instance is needed.
        var options = new DbContextOptionsBuilder<PostgresServerDbContext>()
            .UseNpgsql()
            .Options;
        using var db = new PostgresServerDbContext(options);
        Assert.That(db.Database.HasPendingModelChanges(), Is.False);
        var sql = db.GetService<IMigrator>().GenerateScript(
            "20260701024227_VoiceSelector",
            "20270101121002_ProfileTtsVoice");
        Assert.That(sql, Does.Contain("tts_voice_id text"));
        Assert.That(sql, Does.Not.Contain("tts_voice_id text NOT NULL"));
        Assert.That(sql, Does.Not.Contain("DROP COLUMN"));
    }
}
