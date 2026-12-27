namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase;

/// <summary>
/// Shared revision for rendered public knowledge-base pages.
/// Article HTML is not stored. Home and category pages keep this revision and are dropped when it changes.
/// </summary>
public static class KbPublicRenderCacheKeys
{
    public const string Epoch = "kb:public-render-epoch";
}
