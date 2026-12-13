using System;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

/// <summary>
/// One in-flight create. A second click or Enter while busy does not start another post.
/// </summary>
public sealed class CmsCreateGate
{
    public bool IsBusy { get; private set; }

    public bool TryEnter()
    {
        if (IsBusy)
        {
            return false;
        }

        IsBusy = true;
        return true;
    }

    public void Exit() => IsBusy = false;

    /// <summary>
    /// Enter submits the blank new-item step. It does not submit while a create is already running,
    /// and it does not submit the assistant brief or the write step.
    /// </summary>
    public static bool AcceptsCreateShortcut(int step, bool writeWithHooshvare, bool isBusy, string? key, bool shift) =>
        string.Equals(key, "Enter", StringComparison.Ordinal)
        && !shift
        && !isBusy
        && step == 1
        && !writeWithHooshvare;
}
