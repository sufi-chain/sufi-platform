using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Components.Articles;

public partial class ArticlePreview : KnowledgeBaseComponentBase
{
    [Parameter] public string Content { get; set; } = string.Empty;
    [Parameter] public string LanguageCode { get; set; } = string.Empty;

    [Inject] protected KBArticleContentConverter ContentConverter { get; set; } = default!;

    private bool IsRtl => LanguageCode.StartsWith("fa", StringComparison.OrdinalIgnoreCase) ||
                          LanguageCode.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ||
                          LanguageCode.StartsWith("he", StringComparison.OrdinalIgnoreCase);

    private string PreviewHtml => ContentConverter.RenderForDisplay(Content);
}
