using System.Text.RegularExpressions;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

/// <summary>
/// sufi-chain#457 (QA 8.4.4): after «ذخیره پیش‌نویس» on /create the page stayed on /create with «تغییرات ذخیره‌نشده»
/// and asked to discard before reaching /edit. The editor must leave clean and load the saved article on /edit.
/// </summary>
public class ArticleEditorCreateNavigationTests
{
    private const string EditorPath =
        "modules/helpdesk/src/SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor/Pages/Articles/ArticleEditor.razor.cs";

    [Fact]
    public void Create_marks_the_editor_clean_before_navigating_and_does_not_block_first()
    {
        var source = Read();
        var create = Regex.Match(source, @"var created = await ArticleAppService\.CreateAsync(?<body>.*?)return;", RegexOptions.Singleline);
        Assert.True(create.Success);
        var body = create.Groups["body"].Value;

        var flag = body.IndexOf("_leavingAfterCreate = true;", StringComparison.Ordinal);
        var navigate = body.IndexOf("NavigationManager.NavigateTo(", StringComparison.Ordinal);
        var success = body.IndexOf("Message.SuccessAsync(L[\"KnowledgeBase:ArticleCreated\"])", StringComparison.Ordinal);
        Assert.True(flag >= 0, "create must set _leavingAfterCreate");
        Assert.True(navigate > flag, "the clean flag must be set before NavigateTo");
        Assert.True(success > navigate, "the blocking success message must not run before the navigation");
    }

    [Fact]
    public void IsDirty_respects_the_leaving_flag()
    {
        var source = Read();
        var isDirty = Regex.Match(source, @"private bool IsDirty =>(?<body>.*?);\r?\n", RegexOptions.Singleline);
        Assert.True(isDirty.Success);
        Assert.StartsWith("!_leavingAfterCreate", isDirty.Groups["body"].Value.Trim(), StringComparison.Ordinal);
    }

    [Fact]
    public void Edit_route_on_the_same_instance_loads_the_saved_article_and_clears_the_flag()
    {
        var source = Read();
        var handler = Regex.Match(source, @"protected override async Task OnParametersSetAsync\(\)(?<body>.*?)\r?\n    }\r?\n", RegexOptions.Singleline);
        Assert.True(handler.Success, "ArticleEditor must react to ArticleId changes (/create and /edit share the component)");
        var body = handler.Groups["body"].Value;
        Assert.Contains("_initializedArticleId == ArticleId", body, StringComparison.Ordinal);
        Assert.Contains("await LoadArticleAsync();", body, StringComparison.Ordinal);
        Assert.Contains("_leavingAfterCreate = false;", body, StringComparison.Ordinal);
    }

    private static string Read()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, EditorPath);
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(EditorPath);
    }
}
