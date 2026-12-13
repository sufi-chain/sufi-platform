using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiForms.Blazor.Pages;

public partial class FormCreatePage : SufiFormsComponentBase
{
    [Inject] protected NavigationManager Navigation { get; set; } = default!;

    protected void NavigateToList() => Navigation.NavigateTo("/panel/admin/forms/definitions");
}
