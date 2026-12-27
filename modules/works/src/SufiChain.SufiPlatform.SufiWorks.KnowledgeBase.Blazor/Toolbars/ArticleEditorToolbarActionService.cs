using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Toolbars;

public class ArticleEditorToolbarActionService
{
    public event Func<Task>? AiRequested;
    public event Func<Task>? MediaRequested;
    public event Func<Task>? ImportRequested;
    public event Func<Task>? VersionsRequested;

    public bool CanUseAi { get; set; }
    public bool CanUseMedia { get; set; }
    public bool CanImport { get; set; }
    public bool CanViewVersions { get; set; }
    public bool PublishDenied { get; set; }
    public Guid? ArticleId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? VersionId { get; set; }
    public string LanguageCode { get; set; } = "en";
    public string? Title { get; set; }

    public Task RequestAiAsync()
    {
        return AiRequested?.Invoke() ?? Task.CompletedTask;
    }

    public Task RequestMediaAsync()
    {
        return MediaRequested?.Invoke() ?? Task.CompletedTask;
    }

    public Task RequestImportAsync()
    {
        return ImportRequested?.Invoke() ?? Task.CompletedTask;
    }

    public Task RequestVersionsAsync()
    {
        return VersionsRequested?.Invoke() ?? Task.CompletedTask;
    }

    /// <summary>
    /// Reset the toolbar state to default values.
    /// Call this from the page's Dispose() to prevent toolbar items
    /// from persisting across navigation when using the same scoped service instance.
    /// </summary>
    public void ResetState()
    {
        CanUseAi = false;
        CanUseMedia = false;
        CanImport = false;
        CanViewVersions = false;
        PublishDenied = false;
        ArticleId = null;
        ProjectId = null;
        VersionId = null;
        Title = null;
    }
}
