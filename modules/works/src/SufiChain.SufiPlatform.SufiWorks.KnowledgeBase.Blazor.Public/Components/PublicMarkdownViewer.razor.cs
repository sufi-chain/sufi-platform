using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using KnowledgeBasePublicDisplayOptions = SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.KnowledgeBasePublicDisplayOptions;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Components;

public partial class PublicMarkdownViewer : KnowledgeBasePublicComponentBase
{
    [Parameter] public string Content { get; set; } = string.Empty;
    [Parameter] public string LanguageCode { get; set; } = string.Empty;

    [Inject] protected KBArticleContentConverter ContentConverter { get; set; } = default!;
    [Inject] protected IServiceProvider ServiceProvider { get; set; } = default!;

    private bool IsRtl => LanguageCode.StartsWith("fa", StringComparison.OrdinalIgnoreCase) ||
                          LanguageCode.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ||
                          LanguageCode.StartsWith("he", StringComparison.OrdinalIgnoreCase);

    private bool HideAiContext =>
        ServiceProvider.GetService<KnowledgeBasePublicDisplayOptions>()?.HideAiContextSection ?? true;

    private string PreviewHtml => ContentConverter.RenderForReaders(Content, HideAiContext);
}
