using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.AI;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Components.Articles;

public partial class ArticleRagPanel : KnowledgeBaseComponentBase
{
    [Parameter] public KBArticleDetailDto? Article { get; set; }
    [Parameter] public EventCallback OnRetry { get; set; }
    [Parameter] public EventCallback OnSmokeTest { get; set; }
    [Parameter] public KBFeatureReadinessSmokeTestDto? SmokeResult { get; set; }
    [Parameter] public bool Loading { get; set; }
    [Parameter] public bool SmokeLoading { get; set; }
}
