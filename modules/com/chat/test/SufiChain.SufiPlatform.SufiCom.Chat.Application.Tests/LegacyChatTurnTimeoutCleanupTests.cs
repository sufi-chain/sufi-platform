using System.IO;
using Microsoft.Data.Sqlite;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Settings;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat;

public class LegacyChatTurnTimeoutCleanupTests
{
    [Fact]
    public async Task Cleanup_deletes_only_the_leftover_90_for_host_and_tenant()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await ExecuteAsync(connection, """
            CREATE TABLE "SufiSettings.Settings" (
                Id TEXT NOT NULL PRIMARY KEY,
                Name TEXT NOT NULL,
                Value TEXT NOT NULL,
                ProviderName TEXT NULL,
                ProviderKey TEXT NULL
            );
            INSERT INTO "SufiSettings.Settings" VALUES
                ('host-90', 'Chat.Ai.TurnTimeoutSeconds', '90', 'G', ''),
                ('tenant-90', 'Chat.Ai.TurnTimeoutSeconds', '90', 'T', 'tenant-1'),
                ('user-90', 'Chat.Ai.TurnTimeoutSeconds', '90', 'U', 'user-1'),
                ('host-120', 'Chat.Ai.TurnTimeoutSeconds', '120', 'G', ''),
                ('tenant-0', 'Chat.Ai.TurnTimeoutSeconds', '0', 'T', 'tenant-2'),
                ('other-90', 'Chat.Ai.ResponseWaitSeconds', '90', 'G', '');
            """);

        await ExecuteAsync(connection, LegacyChatTurnTimeoutCleanup.Sql("Microsoft.EntityFrameworkCore.Sqlite"));

        var rows = await ReadAsync(connection, """
            SELECT Id FROM "SufiSettings.Settings" ORDER BY Id;
            """);
        rows.ShouldBe(new[] { "host-120", "other-90", "tenant-0" });

        await ExecuteAsync(connection, """
            INSERT INTO "SufiSettings.Settings" VALUES
                ('later-90', 'Chat.Ai.TurnTimeoutSeconds', '90', 'T', 'tenant-1');
            """);
        var after = await ReadAsync(connection, """
            SELECT Id FROM "SufiSettings.Settings" WHERE Id = 'later-90';
            """);
        after.ShouldBe(new[] { "later-90" });
    }

    [Fact]
    public void Migration_runs_the_cleanup_once_and_does_not_restore_the_90()
    {
        var migration = ReadMigration();
        migration.ShouldContain("LegacyChatTurnTimeoutCleanup.Sql");
        migration.ShouldContain("[Migration(\"20261119183000_ClearLegacyChatTurnTimeout90\")]");
        migration.ShouldContain("SufiPlatformDbContext");

        var downAt = migration.IndexOf("void Down(", StringComparison.Ordinal);
        downAt.ShouldBeGreaterThan(-1);
        var down = migration[downAt..];
        down.ShouldNotContain("migrationBuilder.Sql");
        down.ShouldNotContain("INSERT");

        var sql = LegacyChatTurnTimeoutCleanup.Sql("Microsoft.EntityFrameworkCore.SqlServer");
        sql.ShouldContain("[SufiSettings.Settings]");
        sql.ShouldContain("N'Chat.Ai.TurnTimeoutSeconds'");
        sql.ShouldContain("N'90'");
        sql.ShouldNotContain("ProviderName");
        sql.ShouldContain("OBJECT_ID");
    }

    private static string ReadMigration()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var path = Path.Combine(
                dir.FullName,
                "hosts",
                "SufiChane.SufiPlatform",
                "src",
                "SufiChane.SufiPlatform.EntityFrameworkCore",
                "Migrations",
                "Core",
                "20261119183000_ClearLegacyChatTurnTimeout90.cs");
            if (File.Exists(path))
            {
                return File.ReadAllText(path);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("Legacy turn-timeout migration was not found above " + AppContext.BaseDirectory);
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<string[]> ReadAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            rows.Add(reader.GetString(0));
        }

        return rows.ToArray();
    }
}
