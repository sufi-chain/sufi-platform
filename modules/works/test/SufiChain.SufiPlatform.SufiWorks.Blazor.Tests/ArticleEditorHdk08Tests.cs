using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages.Articles;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Blazor.Tests;

/// <summary>
/// HDK-08. A failed load must not look saved, and a hung AI turn must end with a wait limit.
/// </summary>
public class ArticleEditorHdk08Tests
{
    [Fact]
    public void Failed_load_is_never_saved()
    {
        Assert.Equal(
            ArticleEditorSaveState.LoadFailed,
            ArticleEditorSaveStateResolver.Resolve(loadFailed: true, nothingSavedYet: false, isDirty: false));
    }

    [Fact]
    public void New_article_is_not_saved_yet()
    {
        Assert.Equal(
            ArticleEditorSaveState.NotSavedYet,
            ArticleEditorSaveStateResolver.Resolve(loadFailed: false, nothingSavedYet: true, isDirty: false));
    }

    [Fact]
    public void Dirty_loaded_article_is_unsaved()
    {
        Assert.Equal(
            ArticleEditorSaveState.Unsaved,
            ArticleEditorSaveStateResolver.Resolve(loadFailed: false, nothingSavedYet: false, isDirty: true));
    }

    [Fact]
    public void Clean_loaded_article_is_saved()
    {
        Assert.Equal(
            ArticleEditorSaveState.Saved,
            ArticleEditorSaveStateResolver.Resolve(loadFailed: false, nothingSavedYet: false, isDirty: false));
    }

    [Fact]
    public void Ai_wait_never_drops_below_two_minutes()
    {
        Assert.Equal(TimeSpan.FromSeconds(120), ArticleEditorAiTurn.ResolveTimeout("45"));
        Assert.Equal(TimeSpan.FromSeconds(180), ArticleEditorAiTurn.ResolveTimeout("180"));
    }

    [Fact]
    public async Task Hung_turn_times_out_and_leaves_the_work_running()
    {
        var source = new TaskCompletionSource<int>();
        await Assert.ThrowsAsync<TimeoutException>(() =>
            ArticleEditorAiTurn.WaitAsync(source.Task, TimeSpan.FromMilliseconds(20)));
        Assert.False(source.Task.IsCompleted);
    }
}
