using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace SufiChain.SufiPlatform.Account.Blazor.Pages;

public partial class Profile
{
    public static class ProfileTabs
    {
        public const string Profile = "profile";
        public const string Password = "password";
        public const string TwoFactor = "two-factor";
        public const string LinkedAccounts = "linked-accounts";
    }

    [SupplyParameterFromQuery(Name = "tab")]
    public string? Tab { get; set; }

    [SupplyParameterFromQuery(Name = "returnUrl")]
    public string? ReturnUrl { get; set; }

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    private string _activeTab = ProfileTabs.Profile;
    private string _pageTitle = string.Empty;

    protected override void OnInitialized()
    {
        ApplyTabState(Tab);
    }

    protected override void OnParametersSet()
    {
        ApplyTabState(Tab);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (!firstRender || !string.IsNullOrWhiteSpace(Tab))
        {
            return;
        }

        string? hash;
        try
        {
            hash = await JsRuntime.InvokeAsync<string>("eval", "window.location.hash");
        }
        catch (InvalidOperationException)
        {
            return;
        }
        catch (JSException)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(hash))
        {
            return;
        }

        var next = NormalizeTab(hash.TrimStart('#'));
        if (string.Equals(_activeTab, next, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _activeTab = next;
        _pageTitle = GetTabTitle(_activeTab);
        PageLayout.Title = _pageTitle;
        await InvokeAsync(StateHasChanged);
    }

    private void ApplyTabState(string? tab)
    {
        _activeTab = NormalizeTab(ResolveRequestedTab(tab));
        _pageTitle = GetTabTitle(_activeTab);
        PageLayout.Title = _pageTitle;
    }

    private string? ResolveRequestedTab(string? tab)
    {
        if (!string.IsNullOrWhiteSpace(tab))
        {
            return tab;
        }

        var fragment = NavigationManager.ToAbsoluteUri(NavigationManager.Uri).Fragment;
        return string.IsNullOrWhiteSpace(fragment) ? tab : fragment.TrimStart('#');
    }

    private Task OnActiveTabChangedAsync(string? tabId)
    {
        var next = NormalizeTab(tabId);
        if (string.Equals(_activeTab, next, StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        _activeTab = next;

        var url = $"/panel/portal/profile?tab={Uri.EscapeDataString(next)}";
        if (!string.IsNullOrWhiteSpace(ReturnUrl))
        {
            url += $"&returnUrl={Uri.EscapeDataString(ReturnUrl)}";
        }

        NavigationManager.NavigateTo(url, replace: true);
        return Task.CompletedTask;
    }

    private string GetTabTitle(string tab)
    {
        return tab switch
        {
            ProfileTabs.Password => IdentityL["Menu:ChangePassword"],
            ProfileTabs.TwoFactor => AccountL["Menu:TwoFactor"],
            ProfileTabs.LinkedAccounts => AccountL["Menu:LinkedAccounts"],
            _ => IdentityL["Menu:Profile"]
        };
    }

    private static string NormalizeTab(string? tab)
    {
        return tab?.Trim().ToLowerInvariant() switch
        {
            ProfileTabs.Password => ProfileTabs.Password,
            "change-password" => ProfileTabs.Password,
            "security" => ProfileTabs.TwoFactor,
            ProfileTabs.TwoFactor => ProfileTabs.TwoFactor,
            "twofactor" => ProfileTabs.TwoFactor,
            ProfileTabs.LinkedAccounts => ProfileTabs.LinkedAccounts,
            "linked" => ProfileTabs.LinkedAccounts,
            _ => ProfileTabs.Profile
        };
    }
}
