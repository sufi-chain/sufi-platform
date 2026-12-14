using Microsoft.AspNetCore.Components.Authorization;
using Volo.Abp.Security.Claims;

namespace SufiChain.SufiPlatform.Settings.Blazor.Settings;

/// <summary>
/// Enters the Blazor circuit user before setting-group permission checks.
/// Those checks read <see cref="ICurrentPrincipalAccessor"/>.
/// On an interactive circuit that accessor is anonymous unless the circuit user is applied first.
/// </summary>
public static class SettingComponentAuthorizationScope
{
    /// <summary>
    /// Interactive authentication state is produced in the browser. A task that never
    /// completes would leave Settings on its skeleton with nothing in the server log.
    /// </summary>
    public static readonly TimeSpan AuthenticationTimeout = TimeSpan.FromSeconds(5);

    public static async Task<IDisposable> EnterAsync(
        AuthenticationStateProvider authenticationStateProvider,
        ICurrentPrincipalAccessor principalAccessor,
        TimeSpan? authenticationTimeout = null)
    {
        var state = await authenticationStateProvider.GetAuthenticationStateAsync()
            .WaitAsync(authenticationTimeout ?? AuthenticationTimeout);
        return principalAccessor.Change(state.User);
    }
}
