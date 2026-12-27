namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor;

/// <summary>
/// Close path already used by the Permissions and Features dialogs.
/// SufiBlazor reports the header close button and Escape through <c>OpenChanged(false)</c>.
/// A dirty form confirms with <c>IUiMessageService.ConfirmAsync</c> before that close is kept.
/// </summary>
public sealed class SettingsDialogClose
{
    private bool _confirmingClose;
    private string _baseline = string.Empty;

    public void Capture(string? snapshot) => _baseline = snapshot ?? string.Empty;

    public bool IsDirty(string? snapshot) =>
        !string.Equals(_baseline, snapshot ?? string.Empty, StringComparison.Ordinal);

    public async Task<bool> AllowAsync(bool dirty, Func<Task<bool>> confirm)
    {
        if (!dirty || _confirmingClose)
        {
            return true;
        }

        _confirmingClose = true;
        try
        {
            return await confirm();
        }
        finally
        {
            _confirmingClose = false;
        }
    }

    public async Task HandleOpenChangedAsync(
        bool open,
        bool dirty,
        Func<Task<bool>> confirm,
        Action<bool> setOpen,
        Func<Task> rerender)
    {
        if (open)
        {
            setOpen(true);
            return;
        }

        if (!await AllowAsync(dirty, confirm))
        {
            setOpen(true);
            await rerender();
            return;
        }

        setOpen(false);
    }

    public async Task RequestCloseAsync(bool dirty, Func<Task<bool>> confirm, Action close)
    {
        if (!await AllowAsync(dirty, confirm))
        {
            return;
        }

        close();
    }
}
