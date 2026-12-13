namespace SufiChain.SufiPlatform.SufiCom.Chat.Usage;

/// <summary>
/// Host usage rows are outside the tenant unique index. Collapse duplicate host keys, then create the host index.
/// </summary>
public static class HostUsageCounterIndexMigration
{
    public const string IndexName = "IX_SufiCom.Chat.UsageDailyAggregates_HostCounter";

    public const string TableName = "SufiCom.Chat.UsageDailyAggregates";

    public static string Filter(string? provider)
    {
        return IsSqlite(provider) ? "\"TenantId\" IS NULL" : "[TenantId] IS NULL";
    }

    public static string ReconcileSql(string? provider)
    {
        return IsSqlite(provider) ? SqliteReconcile : SqlServerReconcile;
    }

    private static bool IsSqlite(string? provider)
    {
        return provider?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true;
    }

    private const string SqlServerReconcile = """
        IF OBJECT_ID(N'[SufiCom.Chat.UsageDailyAggregates]', N'U') IS NOT NULL
        BEGIN
            ;WITH ranked AS (
                SELECT
                    Id,
                    ROW_NUMBER() OVER (PARTITION BY CounterKey, Period, PeriodStart ORDER BY Id) AS rn,
                    SUM([Count]) OVER (PARTITION BY CounterKey, Period, PeriodStart) AS totalCount,
                    SUM(TokenCount) OVER (PARTITION BY CounterKey, Period, PeriodStart) AS totalTokens
                FROM [SufiCom.Chat.UsageDailyAggregates]
                WHERE TenantId IS NULL
            )
            UPDATE target
            SET [Count] = ranked.totalCount,
                TokenCount = ranked.totalTokens
            FROM [SufiCom.Chat.UsageDailyAggregates] AS target
            INNER JOIN ranked ON target.Id = ranked.Id
            WHERE ranked.rn = 1;

            ;WITH ranked AS (
                SELECT
                    Id,
                    ROW_NUMBER() OVER (PARTITION BY CounterKey, Period, PeriodStart ORDER BY Id) AS rn
                FROM [SufiCom.Chat.UsageDailyAggregates]
                WHERE TenantId IS NULL
            )
            DELETE target
            FROM [SufiCom.Chat.UsageDailyAggregates] AS target
            INNER JOIN ranked ON target.Id = ranked.Id
            WHERE ranked.rn > 1;
        END
        """;

    private const string SqliteReconcile = """
        UPDATE "SufiCom.Chat.UsageDailyAggregates"
        SET Count = (
                SELECT SUM(d.Count)
                FROM "SufiCom.Chat.UsageDailyAggregates" AS d
                WHERE d.TenantId IS NULL
                  AND d.CounterKey = "SufiCom.Chat.UsageDailyAggregates".CounterKey
                  AND d.Period = "SufiCom.Chat.UsageDailyAggregates".Period
                  AND d.PeriodStart = "SufiCom.Chat.UsageDailyAggregates".PeriodStart
            ),
            TokenCount = (
                SELECT SUM(d.TokenCount)
                FROM "SufiCom.Chat.UsageDailyAggregates" AS d
                WHERE d.TenantId IS NULL
                  AND d.CounterKey = "SufiCom.Chat.UsageDailyAggregates".CounterKey
                  AND d.Period = "SufiCom.Chat.UsageDailyAggregates".Period
                  AND d.PeriodStart = "SufiCom.Chat.UsageDailyAggregates".PeriodStart
            )
        WHERE TenantId IS NULL
          AND Id = (
                SELECT MIN(d.Id)
                FROM "SufiCom.Chat.UsageDailyAggregates" AS d
                WHERE d.TenantId IS NULL
                  AND d.CounterKey = "SufiCom.Chat.UsageDailyAggregates".CounterKey
                  AND d.Period = "SufiCom.Chat.UsageDailyAggregates".Period
                  AND d.PeriodStart = "SufiCom.Chat.UsageDailyAggregates".PeriodStart
            );

        DELETE FROM "SufiCom.Chat.UsageDailyAggregates"
        WHERE TenantId IS NULL
          AND Id <> (
                SELECT MIN(d.Id)
                FROM "SufiCom.Chat.UsageDailyAggregates" AS d
                WHERE d.TenantId IS NULL
                  AND d.CounterKey = "SufiCom.Chat.UsageDailyAggregates".CounterKey
                  AND d.Period = "SufiCom.Chat.UsageDailyAggregates".Period
                  AND d.PeriodStart = "SufiCom.Chat.UsageDailyAggregates".PeriodStart
            );
        """;
}
