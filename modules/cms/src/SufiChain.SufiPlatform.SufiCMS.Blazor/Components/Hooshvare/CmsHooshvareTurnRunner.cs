using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Hooshvare;

/// <summary>Runs one Hooshvare turn outside the Blazor circuit's DI scope (sufi-chain#340 B1).</summary>
public interface ICmsHooshvareTurnRunner
{
    Task<HooshvareRuntimeResultDto> SendAsync(HooshvareRuntimeRequestDto input, CancellationToken cancellationToken = default);
}

/// <summary>
/// sufi-chain#340 B1: a Writer turn can run for minutes (tool rounds plus a long model reply). Before this,
/// it ran on the circuit-scoped <see cref="IHooshvareRuntimeAppService"/>. When the user reloaded or left the
/// page, the circuit scope was disposed, and the turn's late lazy resolutions threw ObjectDisposedException
/// (HooshvareRuntimeAppService line 353, AIUsageRecorder line 45) after the draft had already been saved.
/// Each turn now gets its own scope from the root provider that lives exactly as long as the turn, under the
/// tenant and principal captured from the circuit when the user sent the message.
/// </summary>
public class CmsHooshvareTurnRunner : ICmsHooshvareTurnRunner, ITransientDependency
{
    private readonly IRootServiceProvider _rootServiceProvider;
    private readonly ICurrentPrincipalAccessor _principalAccessor;
    private readonly ICurrentTenant _currentTenant;

    public CmsHooshvareTurnRunner(
        IRootServiceProvider rootServiceProvider,
        ICurrentPrincipalAccessor principalAccessor,
        ICurrentTenant currentTenant)
    {
        _rootServiceProvider = rootServiceProvider;
        _principalAccessor = principalAccessor;
        _currentTenant = currentTenant;
    }

    public virtual async Task<HooshvareRuntimeResultDto> SendAsync(
        HooshvareRuntimeRequestDto input,
        CancellationToken cancellationToken = default)
    {
        // Capture the caller's identity before leaving the circuit scope.
        var principal = _principalAccessor.Principal ?? new ClaimsPrincipal(new ClaimsIdentity());
        var tenantId = _currentTenant.Id;

        await using var scope = _rootServiceProvider.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
        var services = scope.ServiceProvider;
        using (services.GetRequiredService<ICurrentTenant>().Change(tenantId))
        using (services.GetRequiredService<ICurrentPrincipalAccessor>().Change(principal))
        {
            // Stop passes the turn token. Leaving the page still does not cancel, because Dispose only
            // cancels when the component itself is disposed.
            return await services.GetRequiredService<IHooshvareRuntimeAppService>().SendAsync(input, cancellationToken);
        }
    }
}
