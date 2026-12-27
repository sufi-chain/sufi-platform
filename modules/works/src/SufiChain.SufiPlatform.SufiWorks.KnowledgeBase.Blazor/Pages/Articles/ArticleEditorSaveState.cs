namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Pages.Articles;

/// <summary>
/// What the article editor header says about the server copy (HDK-08).
/// </summary>
public enum ArticleEditorSaveState
{
    /// <summary>The article did not load, so nothing in the editor can be saved.</summary>
    LoadFailed,

    /// <summary>Nothing was saved yet: a new article or a language with no translation.</summary>
    NotSavedYet,

    /// <summary>The editor differs from the saved article.</summary>
    Unsaved,

    /// <summary>The editor equals the saved article.</summary>
    Saved
}

public static class ArticleEditorSaveStateResolver
{
    /// <summary>
    /// "Saved" needs a loaded article, a saved translation and no local change.
    /// A failed load, a new article or an unsaved translation never shows "Saved".
    /// </summary>
    public static ArticleEditorSaveState Resolve(bool loadFailed, bool nothingSavedYet, bool isDirty)
    {
        if (loadFailed)
        {
            return ArticleEditorSaveState.LoadFailed;
        }

        if (nothingSavedYet)
        {
            return ArticleEditorSaveState.NotSavedYet;
        }

        return isDirty ? ArticleEditorSaveState.Unsaved : ArticleEditorSaveState.Saved;
    }
}
