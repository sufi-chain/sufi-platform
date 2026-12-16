using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

/// <summary>HDK-33. Save draft follows Articles.Edit. Publish stays on Articles.Publish.</summary>
public class ArticleEditorDraftGrantTests
{
    private const string EditorPath =
        "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor/Pages/Articles/ArticleEditor.razor.cs";

    private const string MarkupPath =
        "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor/Pages/Articles/ArticleEditor.razor";

    [Fact]
    public void SaveDraftButton_WithoutArticlesEdit_IsDisabledOrHidden()
    {
        var source = Read(EditorPath);
        var markup = Read(MarkupPath);
        Assert.Contains("_editDenied = !await IsGrantedAsync(KnowledgeBasePermissions.Articles.Edit)", source, StringComparison.Ordinal);
        Assert.Contains("if (IsArchived || _editDenied)", source, StringComparison.Ordinal);
        Assert.Contains("KnowledgeBase:SaveDraftRequiresPermission", markup, StringComparison.Ordinal);
        Assert.Contains("@if (!_editDenied)", markup, StringComparison.Ordinal);
    }

    [Fact]
    public void SaveDraftButton_WithArticlesEdit_IsEnabled_ForExistingDraft()
    {
        var markup = Read(MarkupPath);
        var enabled = markup.IndexOf("@if (!_editDenied)", StringComparison.Ordinal);
        var button = markup.IndexOf("OnClick=\"@SaveDraftAsync\"", enabled, StringComparison.Ordinal);
        Assert.True(enabled >= 0 && button > enabled);
        // HDK-08 disables Save draft through SaveBlocked, which still includes archived articles.
        var source = Read(EditorPath);
        Assert.Contains("Disabled=\"@SaveBlocked\"", markup.Substring(button, 180), StringComparison.Ordinal);
        Assert.Contains("private bool SaveBlocked => IsArchived || _loadFailed;", source, StringComparison.Ordinal);
    }

    [Fact]
    public void PublishButton_WithoutPublish_StaysDisabled()
    {
        var markup = Read(MarkupPath);
        Assert.Contains("Policy=\"@KnowledgeBasePermissions.Articles.Publish\"", markup, StringComparison.Ordinal);
        Assert.Contains("_publishDenied", markup, StringComparison.Ordinal);
        Assert.Contains("KnowledgeBase:PublishRequiresPermission", markup, StringComparison.Ordinal);
    }

    private static string Read(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
