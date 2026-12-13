namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>Reactions, rating and comments for the current page (interactive island; never output-cached).</summary>
public partial class EngagementBlock : CmsBlockComponentBase
{
    protected Guid PageId => Context.Page?.Id ?? Guid.Empty;
}
