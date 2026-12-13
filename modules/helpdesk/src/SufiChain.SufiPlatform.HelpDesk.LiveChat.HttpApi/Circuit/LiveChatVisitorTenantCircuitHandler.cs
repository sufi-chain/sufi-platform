using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Http;
using Volo.Abp.MultiTenancy;
using BlazorCircuit = Microsoft.AspNetCore.Components.Server.Circuits.Circuit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat;

/// <summary>
/// Keeps the tenant resolved for the circuit's opening HTTP request on later Blazor activities.
/// Interactive Server dispatches button clicks and polls outside the multi-tenancy middleware's
/// <see cref="AsyncLocal{T}"/> scope, so <see cref="ICurrentTenant"/> becomes the host.
/// An anonymous visitor then cannot see a tenant inbox, and a message saved on the first render
/// is invisible to the next send, poll, and operator reply.
/// The captured id is the one the opening request already resolved (domain, cookie, or header).
/// A later activity does not replace a tenant that is already set.
/// </summary>
public class LiveChatVisitorTenantCircuitHandler : CircuitHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly LiveChatEmbeddingSiteContext? _embeddingSite;
    private readonly object _gate = new();
    private Guid? _tenantId;
    private string? _tenantName;

    public LiveChatVisitorTenantCircuitHandler(
        ICurrentTenant currentTenant,
        IHttpContextAccessor? httpContextAccessor = null,
        LiveChatEmbeddingSiteContext? embeddingSite = null)
    {
        _currentTenant = currentTenant;
        _httpContextAccessor = httpContextAccessor;
        _embeddingSite = embeddingSite;
    }

    /// <summary>
    /// After the principal handler, so an inbound activity sees the user and then this tenant.
    /// </summary>
    public override int Order => int.MinValue + 1;

    public override Task OnCircuitOpenedAsync(BlazorCircuit circuit, CancellationToken cancellationToken)
    {
        // Read before the first await. The opening request's tenant is still on this context.
        Remember(_currentTenant.Id, _currentTenant.Name);
        var httpContext = _httpContextAccessor?.HttpContext;
        if (httpContext != null)
        {
            LiveChatEmbeddingSiteCapture.Apply(httpContext, _embeddingSite);
        }

        return Task.CompletedTask;
    }

    public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(
        Func<CircuitInboundActivityContext, Task> next)
    {
        return async context =>
        {
            var tenantId = SnapshotTenantId();
            if (tenantId == null || _currentTenant.Id == tenantId)
            {
                await next(context);
                return;
            }

            using (_currentTenant.Change(tenantId, SnapshotTenantName()))
            {
                await next(context);
            }
        };
    }

    private void Remember(Guid? tenantId, string? tenantName)
    {
        if (tenantId == null)
        {
            return;
        }

        lock (_gate)
        {
            _tenantId = tenantId;
            _tenantName = tenantName;
        }
    }

    private Guid? SnapshotTenantId()
    {
        lock (_gate)
        {
            return _tenantId;
        }
    }

    private string? SnapshotTenantName()
    {
        lock (_gate)
        {
            return _tenantName;
        }
    }
}
