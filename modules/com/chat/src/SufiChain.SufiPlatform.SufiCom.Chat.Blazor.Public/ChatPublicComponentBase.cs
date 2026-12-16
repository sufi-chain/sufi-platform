using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Localization;
using SufiChain.SufiPlatform.UI.Blazor;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using Volo.Abp.Security.Claims;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public;

/// <summary>
/// Base class for shared chat Blazor components used in messenger shells and widgets.
/// </summary>
public abstract class ChatPublicComponentBase : SufiComponentBase
{
    private static readonly string[] UserIdClaimTypes =
    [
        AbpClaimTypes.UserId,
        ClaimTypes.NameIdentifier,
        "sub",
    ];

    private IClock? _clock;
    private TimeZoneInfo _displayZone = UserTimeZoneDisplay.DefaultZone;
    private bool _displayZoneLoaded;

    protected TimeZoneInfo DisplayZone => _displayZone;

    /// <summary>
    /// Authenticated user id resolved from the Blazor authentication state.
    /// <see cref="SufiChain.SufiPlatform.UI.Users.ICurrentUserAccessor"/> defaults to an anonymous stub in UI hosts.
    /// </summary>
    protected Guid? AuthenticatedUserId { get; private set; }

    /// <summary>
    /// Cascading parameter that provides the authentication state task.
    /// This is the proper way to access authentication state in Blazor Server
    /// without violating DI scope restrictions.
    /// </summary>
    [CascadingParameter]
    protected Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    /// <summary>
    /// ABP clock used when converting persisted UTC timestamps for display.
    /// </summary>
    protected IClock Clock => LazyGetRequiredService(ref _clock);

    protected ChatPublicComponentBase()
    {
        LocalizationResource = typeof(ChatPublicResource);
    }

    /// <summary>
    /// Formats a persisted UTC <see cref="DateTime"/> in the tenant time zone.
    /// Persian UI cultures keep Persian digits. This does not call <see cref="DateTime.ToLocalTime"/>.
    /// </summary>
    protected virtual string FormatDateTime(DateTime dateTime, string format = "g")
    {
        return ChatDisplayDigits.Localize(GetDisplayDateTime(dateTime).ToString(format));
    }

    /// <summary>
    /// Converts a persisted UTC timestamp into the tenant time zone for display.
    /// </summary>
    protected virtual DateTime GetDisplayDateTime(DateTime dateTime)
    {
        return UserTimeZoneDisplay.ToDisplayTime(dateTime, _displayZone);
    }

    /// <summary>
    /// Pins the zone for a test or a caller that already resolved it.
    /// </summary>
    protected void UseDisplayZone(TimeZoneInfo zone)
    {
        _displayZone = zone;
        _displayZoneLoaded = true;
    }

    public override async Task SetParametersAsync(ParameterView parameters)
    {
        await base.SetParametersAsync(parameters);
        await EnsureDisplayZoneAsync();
    }

    private async Task EnsureDisplayZoneAsync()
    {
        if (_displayZoneLoaded)
        {
            return;
        }

        _displayZoneLoaded = true;
        try
        {
            _displayZone = await UserTimeZoneDisplay.LoadAsync(ScopedServices);
        }
        catch (Exception exception) when (IsIgnorableLifetimeException(exception) || exception is InvalidOperationException)
        {
        }
    }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        await RefreshAuthenticatedUserIdAsync();
    }

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();
        // Refresh user ID when cascading parameter changes
        await RefreshAuthenticatedUserIdAsync();
    }

    protected virtual async Task RefreshAuthenticatedUserIdAsync()
    {
        if (AuthenticationStateTask == null)
        {
            AuthenticatedUserId = null;
            return;
        }

        try
        {
            var authState = await AuthenticationStateTask;
            AuthenticatedUserId = ResolveAuthenticatedUserId(authState.User);
        }
        catch (InvalidOperationException)
        {
            // Handle cases where authentication state is not available yet
            AuthenticatedUserId = null;
        }
    }

    protected virtual Guid? ResolveAuthenticatedUserId(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        foreach (var claimType in UserIdClaimTypes)
        {
            var value = user.FindFirst(claimType)?.Value;
            if (!string.IsNullOrWhiteSpace(value) && Guid.TryParse(value, out var userId))
            {
                return userId;
            }
        }

        return null;
    }
}
