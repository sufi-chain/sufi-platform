namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.EntityFrameworkCore;

public static class AIHooshvareDbProperties
{
    public static string DbTablePrefix { get; set; } = "SufiAI.Hooshvare.";

    public static string? DbSchema { get; set; }

    public const string ConnectionStringName = "AIHooshvare";
}
