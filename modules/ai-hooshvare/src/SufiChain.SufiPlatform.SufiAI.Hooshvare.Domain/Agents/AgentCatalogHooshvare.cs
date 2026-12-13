using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// A hooshvare the directory can match. Created rows are passed in at query time,
/// so a definition added after startup is visible on the next query.
/// </summary>
public sealed class AgentCatalogHooshvare
{
    public required string Key { get; init; }

    public required string SourceModule { get; init; }

    public required HooshvareKind Kind { get; init; }

    public string? RequiredFeatureName { get; init; }

    public string? RequiredPermissionName { get; init; }

    public bool IsEnabled { get; init; } = true;
}
