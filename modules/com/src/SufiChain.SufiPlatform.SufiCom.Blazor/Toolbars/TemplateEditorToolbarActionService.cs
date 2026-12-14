using System;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCom.Templates;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Toolbars;

public class TemplateEditorToolbarActionService
{
    public event Func<Task>? AiHooshvareRequested;
    public event Func<Task>? VariablesRequested;

    public bool CanUseAiHooshvare { get; set; }
    public bool CanUseVariables { get; set; }
    public TemplateContentFormat ContentFormat { get; set; } = TemplateContentFormat.PlainText;
    public bool IsHtmlTemplate { get; set; }

    public Task RequestAiHooshvareAsync()
    {
        return AiHooshvareRequested?.Invoke() ?? Task.CompletedTask;
    }

    public Task RequestVariablesAsync()
    {
        return VariablesRequested?.Invoke() ?? Task.CompletedTask;
    }
}
