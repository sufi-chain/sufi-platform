using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor.Pages;

public partial class BotStepFlowPage
{
    [Parameter]
    public string BindingKey { get; set; } = string.Empty;

    [SupplyParameterFromQuery(Name = "form")]
    public Guid? Form { get; set; }

    [SupplyParameterFromQuery(Name = "mode")]
    public string? Mode { get; set; }
}
