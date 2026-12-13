using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Templates;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Components.Templates;

public partial class TemplateVariablesPanel : SufiComComponentBase
{
    [Parameter] public IReadOnlyList<TemplateVariableDto> Variables { get; set; } = Array.Empty<TemplateVariableDto>();
    [Parameter] public IReadOnlyList<TemplateBuiltinVariable> BuiltinVariables { get; set; } = TemplateBuiltinVariables.All;
    [Parameter] public IReadOnlyList<string> UndocumentedTokens { get; set; } = Array.Empty<string>();
    [Parameter] public bool AllowEditCatalog { get; set; }
    [Parameter] public List<TemplateVariableDto> EditableVariables { get; set; } = new();
    [Parameter] public EventCallback<List<TemplateVariableDto>> EditableVariablesChanged { get; set; }
    [Parameter] public EventCallback<string> OnInsertVariable { get; set; }

    private Task AddVariableAsync()
    {
        EditableVariables.Add(new TemplateVariableDto());
        return EditableVariablesChanged.InvokeAsync(EditableVariables);
    }

    private Task UpdateVariableKey(int index, string? value)
    {
        EditableVariables[index].Key = value ?? string.Empty;
        return EditableVariablesChanged.InvokeAsync(EditableVariables);
    }

    private Task UpdateVariableSample(int index, string? value)
    {
        EditableVariables[index].SampleValue = value;
        return EditableVariablesChanged.InvokeAsync(EditableVariables);
    }

    private Task UpdateVariableDescription(int index, string? value)
    {
        EditableVariables[index].Description = value ?? string.Empty;
        return EditableVariablesChanged.InvokeAsync(EditableVariables);
    }
}
