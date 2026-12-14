using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using BlazorCircuit = Microsoft.AspNetCore.Components.Server.Circuits.Circuit;

namespace SufiChain.SufiPlatform.UI.Blazor.Server.Circuit;

/// <summary>
/// Copies the circuit <see cref="AuthenticationState"/> into <see cref="ICurrentPrincipalAccessor"/>.
/// Interactive Server renders have no <c>HttpContext</c>, so the HTTP principal accessor is anonymous.
/// Setting-group checks use that accessor and then drop every group.
/// The first Blazor Web root render runs in <c>OnCircuitOpenedAsync</c>, not in an inbound activity,
/// so the principal is held for the life of the circuit and applied again around each inbound activity.
/// </summary>
public class BlazorServerPrincipalCircuitHandler : CircuitHandler
{
    public static readonly TimeSpan DefaultAuthenticationBudget = TimeSpan.FromSeconds(3);

    private readonly AuthenticationStateProvider _authenticationStateProvider;
    private readonly ICurrentPrincipalAccessor _principalAccessor;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<BlazorServerPrincipalCircuitHandler> _logger;
    private readonly TimeSpan _authenticationBudget;
    private readonly object _gate = new();
    private IDisposable? _circuitPrincipal;
    private IDisposable? _circuitTenant;
    private bool _openingTenantCaptured;
    private Guid? _openingTenantId;
    private string? _openingTenantName;

    public BlazorServerPrincipalCircuitHandler(
        AuthenticationStateProvider authenticationStateProvider,
        ICurrentPrincipalAccessor principalAccessor,
        ICurrentTenant currentTenant,
        ILogger<BlazorServerPrincipalCircuitHandler>? logger = null,
        TimeSpan? authenticationBudget = null)
    {
        _authenticationStateProvider = authenticationStateProvider;
        _principalAccessor = principalAccessor;
        _currentTenant = currentTenant;
        _logger = logger ?? NullLogger<BlazorServerPrincipalCircuitHandler>.Instance;
        _authenticationBudget = authenticationBudget ?? DefaultAuthenticationBudget;
    }

    /// <summary>
    /// Runs before other circuit handlers so permission checks in <c>OnCircuitOpenedAsync</c> see the user.
    /// Inbound dispatch wraps from last to first, so this order also makes the principal the outer scope.
    /// </summary>
    public override int Order => int.MinValue;

    public override Task OnCircuitOpenedAsync(BlazorCircuit circuit, CancellationToken cancellationToken)
    {
        // Before any await, and before Replace changes the tenant. Anonymous login has no
        // tenant claim, but the opening HTTP request already resolved one from the host or cookie.
        CaptureOpeningTenant();
        _authenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
        var pending = _authenticationStateProvider.GetAuthenticationStateAsync();
        if (pending.IsCompletedSuccessfully)
        {
            // AsyncLocal set after this method yields does not flow back to the circuit host.
            // The first root render runs after OnCircuitOpenedAsync returns, so the user has to
            // be applied on this execution context before the first await.
            Replace(pending.Result.User);
            return Task.CompletedTask;
        }

        return ApplyWithBudgetAsync(pending, cancellationToken);
    }

    public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(
        Func<CircuitInboundActivityContext, Task> next)
    {
        return context =>
        {
            // Capture before the first await. A later yield does not keep the middleware tenant.
            CaptureOpeningTenant();
            return DispatchAsync(context, next);
        };
    }

    private async Task DispatchAsync(
        CircuitInboundActivityContext context,
        Func<CircuitInboundActivityContext, Task> next)
    {
        AuthenticationState? state;
        try
        {
            state = await _authenticationStateProvider.GetAuthenticationStateAsync().WaitAsync(_authenticationBudget);
        }
        catch (TimeoutException)
        {
            _logger.LogWarning(
                "Circuit authentication state exceeded {BudgetMs} ms. Continuing with the current principal.",
                _authenticationBudget.TotalMilliseconds);
            await next(context);
            return;
        }

        using (_principalAccessor.Change(state.User))
        using (EnterTenant(state.User))
        {
            await next(context);
        }
    }

    private async Task ApplyWithBudgetAsync(Task<AuthenticationState> pending, CancellationToken cancellationToken)
    {
        try
        {
            await pending.WaitAsync(_authenticationBudget, cancellationToken);
        }
        catch (TimeoutException)
        {
            _logger.LogWarning(
                "Circuit open waited {BudgetMs} ms for authentication state. The first render continues, and a later state change applies the user.",
                _authenticationBudget.TotalMilliseconds);
            return;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Circuit authentication state did not complete. The first render continues.");
            return;
        }

        if (pending.IsCompletedSuccessfully)
        {
            Replace(pending.Result.User);
        }
    }

    public override Task OnCircuitClosedAsync(BlazorCircuit circuit, CancellationToken cancellationToken)
    {
        _authenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
        Replace(null);
        return Task.CompletedTask;
    }

    private void OnAuthenticationStateChanged(Task<AuthenticationState> task)
    {
        if (task.IsCompletedSuccessfully)
        {
            Replace(task.Result.User);
            return;
        }

        _ = ApplyAsync(task);
    }

    private async Task ApplyAsync(Task<AuthenticationState> task)
    {
        try
        {
            var state = await task;
            Replace(state.User);
        }
        catch (Exception)
        {
            // Keep the previous principal when the authentication task fails.
        }
    }

    private void Replace(ClaimsPrincipal? principal)
    {
        CaptureOpeningTenant();
        lock (_gate)
        {
            _circuitPrincipal?.Dispose();
            _circuitTenant?.Dispose();
            if (principal == null)
            {
                _circuitPrincipal = null;
                _circuitTenant = null;
                return;
            }

            _circuitPrincipal = _principalAccessor.Change(principal);
            _circuitTenant = EnterTenant(principal);
        }
    }

    /// <summary>
    /// A signed-in principal carries the tenant. An anonymous account page does not, so it keeps
    /// the tenant resolved for the opening request. Forcing host here made password sign-in
    /// load a host user and the later complete-login GET reject that id (V279).
    /// </summary>
    private IDisposable EnterTenant(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated == true)
        {
            return _currentTenant.Change(ReadTenantId(principal));
        }

        return _currentTenant.Change(_openingTenantId, _openingTenantName);
    }

    private void CaptureOpeningTenant()
    {
        if (_openingTenantCaptured)
        {
            return;
        }

        lock (_gate)
        {
            if (_openingTenantCaptured)
            {
                return;
            }

            _openingTenantCaptured = true;
            _openingTenantId = _currentTenant.Id;
            _openingTenantName = _currentTenant.Name;
        }
    }

    private static Guid? ReadTenantId(ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(AbpClaimTypes.TenantId)?.Value;
        return Guid.TryParse(value, out var tenantId) ? tenantId : null;
    }
}
