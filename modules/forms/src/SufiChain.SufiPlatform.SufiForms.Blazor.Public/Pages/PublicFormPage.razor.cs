using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Public.Pages;

public partial class PublicFormPage : SufiFormsPublicComponentBase
{
    [Parameter] public string FormKey { get; set; } = string.Empty;
    [Parameter] public string? Culture { get; set; }

    private string? _title;
}
