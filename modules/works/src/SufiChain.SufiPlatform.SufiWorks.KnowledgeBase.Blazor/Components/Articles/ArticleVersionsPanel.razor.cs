using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Components.Articles;

public partial class ArticleVersionsPanel : KnowledgeBaseComponentBase
{
    [Parameter] public IReadOnlyList<KBArticleVersionListDto> Versions { get; set; } = Array.Empty<KBArticleVersionListDto>();
    [Parameter] public string CurrentContent { get; set; } = string.Empty;
    [Parameter] public KBArticleVersionListDto? SelectedVersion { get; set; }
    [Parameter] public string SelectedVersionContent { get; set; } = string.Empty;
    [Parameter] public EventCallback<int> OnSelectVersion { get; set; }
    [Parameter] public EventCallback<int> OnRestore { get; set; }
    [Parameter] public bool CanRestore { get; set; }

    protected virtual string ShortCommit(string? commitHash)
    {
        return string.IsNullOrWhiteSpace(commitHash)
            ? string.Empty
            : commitHash[..Math.Min(12, commitHash.Length)];
    }
}
