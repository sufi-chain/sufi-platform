using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Blocks;

/// <summary>
/// Sign-in link beside the language switcher. A signed-in visitor sees their user name and a link to the panel.
/// </summary>
public partial class AccountLoginBlock : CmsBlockComponentBase
{
    public const string StylePath = "/_content/SufiChain.SufiPlatform.SufiCMS.Public.Blazor/cms-account-login.css";

    public const string PanelPath = "/panel/dashboard";

    private static readonly string[] UserNameClaimTypes =
    [
        "preferred_username",
        ClaimTypes.Name,
        ClaimTypes.Email,
    ];

    [CascadingParameter]
    private HttpContext? HttpContext { get; set; }

    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationState { get; set; }

    private bool _signedIn;

    private string? _userName;

    protected bool SignedIn => _signedIn;

    protected string CssClass => SignedIn ? "cms-account-login cms-account-login--signed-in" : "cms-account-login";

    protected string Label => SignedIn ? DisplayName : L["Block:AccountLogin:LogIn"];

    protected string Href => SignedIn
        ? PanelPath
        : "/account/login";

    private string DisplayName => string.IsNullOrWhiteSpace(_userName)
        ? L["Block:AccountLogin:Account"]
        : _userName;

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();
        await RefreshVisitorAsync();
    }

    private async Task RefreshVisitorAsync()
    {
        // Prefer SSR context so the first paint already shows the signed-in label.
        if (Context.IsAuthenticated || !string.IsNullOrWhiteSpace(Context.AccountName))
        {
            _signedIn = true;
            _userName = string.IsNullOrWhiteSpace(Context.AccountName) ? null : Context.AccountName.Trim();
            return;
        }

        var principal = Authenticated(HttpContext?.User) ?? await AuthenticatedFromStateAsync();
        if (principal != null)
        {
            _signedIn = true;
            _userName = ResolveDisplayName(principal);
            return;
        }

        if (TryReadAccessor(out var userName))
        {
            _signedIn = true;
            _userName = userName;
            return;
        }

        _signedIn = false;
        _userName = null;
    }

    private async Task<ClaimsPrincipal?> AuthenticatedFromStateAsync()
    {
        if (AuthenticationState == null)
        {
            return null;
        }

        try
        {
            var state = await AuthenticationState;
            return Authenticated(state.User);
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// The component scope's user accessor is not the request principal. Use it only when the request has no principal.
    /// </summary>
    private bool TryReadAccessor(out string? userName)
    {
        userName = null;
        try
        {
            if (!CurrentUser.IsAuthenticated)
            {
                return false;
            }

            userName = FirstNonEmpty(
                CurrentUser.UserName,
                JoinName(CurrentUser.Name, CurrentUser.SurName),
                CurrentUser.Email);
            return true;
        }
        catch (Exception exception) when (IsIgnorableLifetimeException(exception))
        {
            return false;
        }
    }

    private static ClaimsPrincipal? Authenticated(ClaimsPrincipal? principal) =>
        principal?.Identity?.IsAuthenticated == true ? principal : null;

    public static string? ResolveDisplayName(ClaimsPrincipal principal)
    {
        foreach (var claimType in UserNameClaimTypes)
        {
            var value = principal.FindFirst(claimType)?.Value;
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        var identityName = principal.Identity?.Name;
        if (!string.IsNullOrWhiteSpace(identityName))
        {
            return identityName.Trim();
        }

        return FirstNonEmpty(
            JoinName(principal.FindFirst(ClaimTypes.GivenName)?.Value, principal.FindFirst(ClaimTypes.Surname)?.Value),
            principal.FindFirst(ClaimTypes.Email)?.Value);
    }

    private static string? JoinName(string? given, string? surname)
    {
        var full = string.Join(' ', new[] { given, surname }.Where(part => !string.IsNullOrWhiteSpace(part))).Trim();
        return string.IsNullOrEmpty(full) ? null : full;
    }

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();
}
