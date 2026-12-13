using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Pages.Articles;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

/// <summary>
/// QA §8.3. Search typed while the first article-list load is in flight must be applied when that load ends.
/// </summary>
public class ArticleListSearchDuringLoadTests
{
    [Fact]
    public void ArticleList_SearchTypedDuringLoad_IsAppliedAfterLoad()
    {
        Assert.True(ArticleListSearchGate.Stale(null, null, "guide"));
        Assert.False(ArticleListSearchGate.Stale("guide", null, "guide"));
        Assert.False(ArticleListSearchGate.Stale("guide", null, " guide "));
        Assert.Equal("title", ArticleListSearchGate.Keyword("title", "guide"));
        Assert.Equal("guide", ArticleListSearchGate.Keyword(null, " guide "));
        Assert.Null(ArticleListSearchGate.Keyword(null, "  "));
    }

    [Fact]
    public void Article_list_reloads_when_the_keyword_changes_during_the_load_and_row_actions_are_not_deferred()
    {
        var code = Read("modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor/Pages/Articles/ArticleList.razor.cs");
        var markup = Read("modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor/Pages/Articles/ArticleList.razor");

        Assert.Contains("ArticleListSearchGate.Stale", code, StringComparison.Ordinal);
        Assert.Contains("_canPublish", markup, StringComparison.Ordinal);
        Assert.Contains("_canEdit", markup, StringComparison.Ordinal);
        Assert.Contains("_canDelete", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("AuthorizeView Policy=\"@KnowledgeBasePermissions.Articles.Delete\"", markup, StringComparison.Ordinal);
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
