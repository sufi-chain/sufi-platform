using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Launchers;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Public.Components;

public partial class ChatAgentToolbarButton : IDisposable
{
    [Inject] protected NavigationManager Navigation { get; set; } = default!;

    private bool _visible;
    private bool _here;

    protected override async Task OnInitializedAsync()
    {
        Navigation.LocationChanged += OnLocationChanged;
        var agentsEnabled = await FeatureChecker.IsEnabledAsync(SufiAiHooshvaresFeatures.Agents);
        var inbox = await IsGrantedAsync(ChatPermissions.Inbox.User);
        var agents = await IsGrantedAsync(AIHooshvarePermissions.Agents);
        _visible = GlobalAiLauncherPolicy.CanOpenChatAgent(agentsEnabled, inbox, agents);
        _here = IsAgentPage(Navigation.Uri);
    }

    private void OnLocationChanged(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs args)
    {
        var here = IsAgentPage(args.Location);
        if (here == _here)
        {
            return;
        }

        _here = here;
        _ = InvokeAsync(StateHasChanged);
    }

    private Task OpenAsync()
    {
        Navigation.NavigateTo(GlobalAiLauncherPolicy.FullPageRoute + "/home");
        return Task.CompletedTask;
    }

    private static bool IsAgentPage(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
        {
            return false;
        }

        var path = parsed.AbsolutePath.TrimEnd('/');
        return path.Equals(GlobalAiLauncherPolicy.FullPageRoute, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(GlobalAiLauncherPolicy.FullPageRoute + "/", StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        Navigation.LocationChanged -= OnLocationChanged;
    }
}
