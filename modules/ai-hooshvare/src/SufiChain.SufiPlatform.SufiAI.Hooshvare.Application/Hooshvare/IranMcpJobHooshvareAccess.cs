using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using Volo.Abp.DependencyInjection;
using SufiChain.SufiPlatform.Features;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Host Iran MCP Smart Assistants. A tenant reads host rows in place when
/// <see cref="SufiAiHooshvaresFeatures.IranMcp"/> is on. Selection is by key source
/// (<c>IranMcp:</c>), never by display-name prefix. The seed never copies them.
/// </summary>
public class IranMcpJobHooshvareAccess : ITransientDependency
{
    public const string KeyPrefix = "IranMcp:";

    /// <summary>
    /// Legacy job keys (pre-group consolidation). Still recognized for feature-gated lookup.
    /// </summary>
    public static readonly IReadOnlySet<string> Keys = new HashSet<string>(StringComparer.Ordinal)
    {
        "IranMcp:ShoppingPrices",
        "IranMcp:TravelSearch",
        "IranMcp:MarketWatch",
        "IranMcp:ClassifiedsLookup",
        "IranMcp:NewsInfo",
        "IranMcp:Delivery",
        "IranMcp:Hiring"
    };

    /// <summary>
    /// Six public Smart Assistant groups that replace the legacy 35 rows in Inbox.
    /// </summary>
    public static readonly IReadOnlySet<string> GroupKeys = new HashSet<string>(StringComparer.Ordinal)
    {
        "IranMcp:GroupNews",
        "IranMcp:GroupPrices",
        "IranMcp:GroupShopping",
        "IranMcp:GroupTravel",
        "IranMcp:GroupJobs",
        "IranMcp:GroupLearning"
    };

    protected IFeatureChecker FeatureChecker { get; }

    public IranMcpJobHooshvareAccess(IFeatureChecker featureChecker)
    {
        FeatureChecker = featureChecker;
    }

    public static bool IsIranMcpKey(string? key)
    {
        return !string.IsNullOrWhiteSpace(key)
               && key.StartsWith(KeyPrefix, StringComparison.Ordinal);
    }

    public static bool IsGroupKey(string? key)
    {
        return !string.IsNullOrWhiteSpace(key) && GroupKeys.Contains(key);
    }

    /// <summary>
    /// Legacy seven job keys that require the IranMcp feature gate in seed validation.
    /// Catalog/inbox discovery uses <see cref="IsIranMcpKey"/> instead.
    /// </summary>
    public static bool IsJobKey(string? key)
    {
        return !string.IsNullOrWhiteSpace(key) && Keys.Contains(key);
    }

    public virtual Task<bool> IsEnabledAsync()
    {
        return FeatureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.IranMcp);
    }
}
