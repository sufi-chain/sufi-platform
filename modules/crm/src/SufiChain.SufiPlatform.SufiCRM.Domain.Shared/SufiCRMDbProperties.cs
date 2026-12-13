namespace SufiChain.SufiPlatform.SufiCRM;

public static class SufiCRMDbProperties
{
    public const string ConnectionStringName = "SufiCRM";

    public static string DbTablePrefix { get; set; } = "SufiCRM.";

    public static string? DbSchema { get; set; }
}
