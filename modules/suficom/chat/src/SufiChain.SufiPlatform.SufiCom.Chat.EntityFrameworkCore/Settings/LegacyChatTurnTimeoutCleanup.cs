namespace SufiChain.SufiPlatform.SufiCom.Chat.Settings;

/// <summary>
/// One-shot data cleanup for the 10-26 no-op. Stored <c>Chat.Ai.TurnTimeoutSeconds</c> rows
/// of <c>90</c> were left in place while the value was ignored. They are a live cap again,
/// so this statement removes only that leftover. A 90 written after the migration has been
/// applied is a later choice and is not deleted, because EF records the migration once in
/// <c>__EFMigrationsHistory_Core</c>.
/// </summary>
public static class LegacyChatTurnTimeoutCleanup
{
    public const string TableName = "SufiSettings.Settings";

    public const string LegacyValue = "90";

    public static string Sql(string? provider)
    {
        var name = ChatSettingNames.Ai.TurnTimeoutSeconds;
        if (IsSqlite(provider))
        {
            return $"""
                DELETE FROM "{TableName}"
                WHERE "Name" = '{name}'
                  AND "Value" = '{LegacyValue}';
                """;
        }

        return $"""
            IF OBJECT_ID(N'[{TableName}]', N'U') IS NOT NULL
            BEGIN
                DELETE FROM [{TableName}]
                WHERE [Name] = N'{name}'
                  AND [Value] = N'{LegacyValue}';
            END
            """;
    }

    private static bool IsSqlite(string? provider)
    {
        return provider?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true;
    }
}
