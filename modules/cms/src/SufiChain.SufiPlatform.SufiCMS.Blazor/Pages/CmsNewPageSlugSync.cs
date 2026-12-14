namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

/// <summary>
/// Title-to-slug sync for the new-page dialog. A title keystroke only proposes a slug after a pause,
/// and a slug the user has focused or typed is left alone, including a proposal that was already queued.
/// </summary>
public sealed class CmsNewPageSlugSync
{
    public const int DebounceMilliseconds = 300;

    private bool _edited;
    private int _generation;

    public bool Edited => _edited;

    public void Reset()
    {
        _edited = false;
        _generation++;
    }

    public void MarkEdited() => _edited = true;

    /// <summary>A negative generation means the title must not change the slug.</summary>
    public int BeginTitleChange() => _edited ? -1 : ++_generation;

    public string? Apply(int generation, string? title)
    {
        if (_edited || generation < 0 || generation != _generation)
        {
            return null;
        }

        return CmsUi.Slugify(title);
    }
}
