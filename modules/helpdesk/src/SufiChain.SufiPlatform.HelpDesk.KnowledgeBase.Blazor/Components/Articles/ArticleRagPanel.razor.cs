using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.AI;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Components.Articles;

public partial class ArticleRagPanel : KnowledgeBaseComponentBase
{
    [Parameter] public KBArticleDetailDto? Article { get; set; }
    [Parameter] public EventCallback OnRetry { get; set; }
    [Parameter] public EventCallback OnSmokeTest { get; set; }
    [Parameter] public KBFeatureReadinessSmokeTestDto? SmokeResult { get; set; }
    [Parameter] public bool Loading { get; set; }
    [Parameter] public bool SmokeLoading { get; set; }
}
