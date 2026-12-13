namespace SufiChain.SufiPlatform.SufiForms;

/// <summary>
/// Database table prefix and connection string name for the SufiForms module.
/// </summary>
public static class SufiFormsDbProperties
{
    public static string DbTablePrefix { get; set; } = "SufiForms.";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "SufiForms";
}
