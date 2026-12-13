using SufiChain.SufiPlatform.SufiCMS;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiCMS.Delivery;

public interface ICmsPublicHostGate
{
    Task<CmsPublicHostHold> OpenAsync(string? host);

    /// <summary>
    /// Opens the tenant that owns a published asset. The host is the public site name.
    /// An unknown host is rejected. A host site clears any ambient tenant, so a caller-supplied
    /// tenant id cannot choose whose stylesheet is returned.
    /// </summary>
    Task<CmsPublicHostHold> OpenAssetAsync(string? host);

    Task InvalidateAsync();
}

/// <summary>
/// The host decision for one delivery call.
/// <see cref="Activate"/> must run in the method that reads CMS data. A tenant change made
/// inside <see cref="ICmsPublicHostGate.OpenAsync"/> does not survive that method's return.
/// </summary>
public sealed class CmsPublicHostHold : IDisposable
{
    private readonly IDisposable? _scope;

    public CmsPublicHostHold(CmsPublicHostDecision decision, bool reject, IDisposable? scope, bool clearTenant = false)
    {
        Decision = decision;
        Reject = reject;
        ClearTenant = clearTenant;
        _scope = scope;
    }

    public CmsPublicHostDecision Decision { get; }

    public bool Reject { get; }

    public bool ClearTenant { get; }

    /// <summary>
    /// Switches the caller to the resolved tenant. Call it in the method that then awaits CMS reads.
    /// </summary>
    public IDisposable Activate(ICurrentTenant current)
    {
        if (Reject)
        {
            return Empty.Instance;
        }

        if (ClearTenant)
        {
            return current.Change(null);
        }

        if (Decision.Kind == CmsPublicHostDecisionKind.Tenant && Decision.TenantId.HasValue)
        {
            return current.Change(Decision.TenantId);
        }

        return Empty.Instance;
    }

    public void Dispose() => _scope?.Dispose();

    private sealed class Empty : IDisposable
    {
        public static readonly Empty Instance = new();

        public void Dispose()
        {
        }
    }
}
