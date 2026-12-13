namespace SufiChain.SufiPlatform.SufiCom.Blazor.Pages.Admin;

/// <summary>
/// Tracks template editor content so the first editor echo after a load is the baseline,
/// and later edits both count as unsaved and update the character count.
/// </summary>
public sealed class MessageTemplateDraft
{
    private string _loadedContent = string.Empty;
    private bool _awaitingEditorBaseline;

    public string Content { get; private set; } = string.Empty;

    public int CharacterCount => Content.Length;

    public bool IsDirty => !string.Equals(Content, _loadedContent, StringComparison.Ordinal);

    public bool ShouldPromptBeforeLeave => IsDirty;

    public void Load(string content)
    {
        Content = content ?? string.Empty;
        _loadedContent = Content;
        _awaitingEditorBaseline = true;
    }

    public void OnEditorValueChanged(string? value)
    {
        var next = value ?? string.Empty;
        Content = next;
        if (_awaitingEditorBaseline)
        {
            _loadedContent = next;
            _awaitingEditorBaseline = false;
        }
    }

    public void MarkSaved()
    {
        _loadedContent = Content;
        _awaitingEditorBaseline = false;
    }
}
