using System.Text.RegularExpressions;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

/// <summary>
/// QA §10.5. A disabled Article hooshvare must not open an error dialog on load.
/// The Unsaved badge and an empty Slug were checked against the current editor and do not reproduce:
/// Tiptap's initial markdown document and a programmatic setContent emit no update, so the editor
/// does not write a normalized body back into the page, and the Slug field is bound to the loaded article.
/// </summary>
public class ArticleEditorLoadQuietTests
{
    private const string EditorPath =
        "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor/Pages/Articles/ArticleEditor.razor.cs";

    private const string MarkupPath =
        "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor/Pages/Articles/ArticleEditor.razor";

    [Fact]
    public void Feature_check_runs_before_any_ai_session_on_open_and_after_create()
    {
        var source = Read(EditorPath);
        AssertOrder(source, "protected override async Task OnInitializedAsync()", "ApplyArticleHooshvareFeatureAsync", "if (_canUseAi)", "LoadAiSessionAsync");
        AssertOrder(source, "protected override async Task OnParametersSetAsync()", "ApplyArticleHooshvareFeatureAsync", "if (_canUseAi)", "LoadAiSessionAsync");
    }

    [Fact]
    public void Configuration_failures_do_not_open_an_error_dialog()
    {
        var source = Read(EditorPath);
        var catchBody = Regex.Match(
            source,
            @"catch \(Exception ex\)(?<body>.*?)\r?\n    \}\r?\n\r?\n    private string\? TryDescribe",
            RegexOptions.Singleline);
        Assert.True(catchBody.Success);
        var body = catchBody.Groups["body"].Value;
        var quiet = body.IndexOf("IsArticleEditorHooshvareFailure(business.Code)", StringComparison.Ordinal);
        var dialog = body.IndexOf("Message.ErrorAsync", StringComparison.Ordinal);
        Assert.True(quiet >= 0);
        Assert.True(dialog > quiet, "the error dialog must stay after the configuration return");
        Assert.Contains("return;", body.Substring(quiet, dialog - quiet), StringComparison.Ordinal);
    }

    [Fact]
    public void Load_baselines_content_and_shows_the_article_slug()
    {
        var source = Read(EditorPath);
        var load = Regex.Match(source, @"private async Task LoadArticleAsync\(\)(?<body>.*?)\r?\n    \}\r?\n", RegexOptions.Singleline);
        Assert.True(load.Success);
        var body = load.Groups["body"].Value;
        Assert.Contains("_slug = _article.Slug;", body, StringComparison.Ordinal);
        var content = body.IndexOf("_content = _article.Content;", StringComparison.Ordinal);
        var baseline = body.IndexOf("_loadedContent = _article.Content;", StringComparison.Ordinal);
        Assert.True(content >= 0 && baseline > content);

        var markup = Read(MarkupPath);
        Assert.Contains("@bind-Value=\"_slug\"", markup, StringComparison.Ordinal);
        // HDK-08 moved the header off the inline IsDirty ternary. The indicator still shows UnsavedChanges when the editor differs from the saved article.
        Assert.Contains("data-testid=\"kb-editor-save-state\"", markup, StringComparison.Ordinal);
        Assert.Contains("@SaveStateText", markup, StringComparison.Ordinal);
        Assert.Contains("ArticleEditorSaveState.Unsaved => L[\"KnowledgeBase:UnsavedChanges\"]", source, StringComparison.Ordinal);
        Assert.Contains("ArticleEditorSaveStateResolver.Resolve(", source, StringComparison.Ordinal);
        Assert.Contains("IsDirty);", source, StringComparison.Ordinal);
        var resolver = Read(
            "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor/Pages/Articles/ArticleEditorSaveState.cs");
        Assert.Contains("return isDirty ? ArticleEditorSaveState.Unsaved : ArticleEditorSaveState.Saved;", resolver, StringComparison.Ordinal);
    }

    private static void AssertOrder(string source, string method, params string[] markers)
    {
        var start = source.IndexOf(method, StringComparison.Ordinal);
        Assert.True(start >= 0, method);
        var cursor = start;
        foreach (var marker in markers)
        {
            var next = source.IndexOf(marker, cursor, StringComparison.Ordinal);
            Assert.True(next > cursor, $"{marker} must follow the previous marker in {method}");
            cursor = next + marker.Length;
        }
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
