using System;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Editors;

/// <summary>
/// The post editor listens for this so the toolbar can open <c>CmsMediaPicker</c> without a File Manager detour.
/// </summary>
public sealed class CmsPostImageInsertService
{
    public event Func<Task>? InsertRequested;

    public Task RequestAsync() => InsertRequested?.Invoke() ?? Task.CompletedTask;
}
