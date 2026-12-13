namespace SufiChain.SufiPlatform.SufiCMS;

public static class SufiCMSDbProperties
{
    public static string DbTablePrefix { get; set; } = "SufiCMS.";
    public static string? DbSchema { get; set; } = null;
    public const string ConnectionStringName = "SufiCMS";
}
