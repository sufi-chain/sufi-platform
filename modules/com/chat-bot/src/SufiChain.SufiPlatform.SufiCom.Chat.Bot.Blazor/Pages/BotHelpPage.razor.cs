using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor.Pages;

public partial class BotHelpPage
{
    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    [Parameter]
    public string? BindingKey { get; set; }

    [SupplyParameterFromQuery(Name = "form")]
    public Guid? Form { get; set; }

    [SupplyParameterFromQuery(Name = "mode")]
    public string? Mode { get; set; }

    private string _key = string.Empty;

    protected void Open()
    {
        if (!string.IsNullOrWhiteSpace(_key))
        {
            Navigation.NavigateTo($"/help/{_key.Trim()}");
        }
    }
}
