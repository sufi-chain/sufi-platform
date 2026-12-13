namespace SufiChain.SufiPlatform.SufiCom;

public static class SufiComDbProperties
{
    public static string DbTablePrefix { get; set; } = "SufiCom.";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "SufiCom";
}

