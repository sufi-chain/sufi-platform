using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Components;

public partial class DynamicFormRenderer : SufiFormsComponentBase
{
    [Parameter] public FormDefinitionDto Definition { get; set; } = default!;
    [Parameter] public Dictionary<string, object?> Values { get; set; } = default!;
    [Parameter] public EventCallback<Dictionary<string, object?>> ValuesChanged { get; set; }
}
