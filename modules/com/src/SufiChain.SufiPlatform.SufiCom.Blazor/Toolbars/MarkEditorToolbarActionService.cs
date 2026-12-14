using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCom.Templates;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Toolbars;

public class MarkEditorToolbarActionService
{
    public event Func<Task>? VariablesRequested;

    public bool CanUseVariables { get; set; }
    public string TemplateKey { get; set; } = "";
    public string Culture { get; set; } = "";
    public MessageChannel Channel { get; set; }

    public Task RequestVariablesAsync()
    {
        return VariablesRequested?.Invoke() ?? Task.CompletedTask;
    }

    /// <summary>
    /// Reset the toolbar state to default values.
    /// Call this from the page's Dispose() to prevent toolbar items
    /// from persisting across navigation when using the same scoped service instance.
    /// </summary>
    public void ResetState()
    {
        CanUseVariables = false;
        TemplateKey = "";
        Culture = "";
    }
}
