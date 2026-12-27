namespace SufiChain.SufiPlatform.SufiWorks;

public static class SufiWorksDbProperties
{
    public const string ConnectionStringName = "SufiWorks";

    public static string DbTablePrefix { get; set; } = "SufiWorks.";

    public static string? DbSchema { get; set; }
}
